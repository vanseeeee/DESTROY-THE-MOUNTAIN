using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Mountain
{
    [RequireComponent(typeof(DestructibleMountain))]
    public sealed class MountainSave : MonoBehaviour
    {
        private DestructibleMountain mountain;
        private readonly List<DigCommand> journal = new List<DigCommand>();
        private string path, message;
        private int savedCount, savedRevision;
        private float nextSave, hideMessage;
        private bool writable;

        private void Start()
        {
            mountain = GetComponent<DestructibleMountain>();
            mountain.Generate();
            path = Path.Combine(Application.persistentDataPath, $"mountain-{mountain.Seed}.dtm");
            try
            {
                if (!File.Exists(path) && File.Exists(path + ".bak"))
                    throw new FileNotFoundException("Primary save missing.");
                if (File.Exists(path))
                {
                    journal.AddRange(DigJournal.Read(path, mountain.Seed, out var inventory));
                    mountain.Restore(journal, inventory);
                    savedCount = journal.Count;
                    Notify($"Гора загружена · {savedCount} ударов");
                }
                writable = true;
            }
            catch (Exception error) when (IsFileError(error))
            {
                // A failed load must never be replaced by an empty autosave.
                Debug.LogError($"Cannot read {path}. Saving disabled. {error}");
                Notify("Не удалось загрузить гору. Сохранение отключено.", true);
                TryBackup();
            }
            mountain.Dug += journal.Add;
            nextSave = Time.unscaledTime + 60;
        }

        private void TryBackup()
        {
            if (!File.Exists(path + ".bak")) return;
            try
            {
                var backup = DigJournal.Read(path + ".bak", mountain.Seed, out var inventory);
                mountain.Restore(backup, inventory);
                Notify("Загружена резервная копия. Сохранение отключено.", true);
            }
            catch (Exception error) when (IsFileError(error)) { Debug.LogError(error); }
        }

        private static bool IsFileError(Exception e) =>
            e is IOException || e is UnauthorizedAccessException || e is InvalidDataException;

        private void Update()
        {
            if (!writable) return;
            bool manual = Keyboard.current?.f5Key.wasPressedThisFrame == true;
            if (!manual && Time.unscaledTime < nextSave) return;
            Save(manual);
            nextSave = Time.unscaledTime + 60;
        }

        private void Save(bool manual)
        {
            if (!writable) return;
            if (journal.Count == savedCount && mountain.Inventory.Revision == savedRevision)
            {
                if (manual) Notify("Нет новых изменений");
                return;
            }
            try
            {
                DigJournal.Write(path, mountain.Seed, journal, mountain.Inventory);
                savedRevision = mountain.Inventory.Revision;
                savedCount = journal.Count;
                if (manual) Notify("Гора сохранена");
            }
            catch (Exception error) when (IsFileError(error))
            {
                Notify("Ошибка сохранения горы");
                Debug.LogError($"Cannot save {path}. {error}");
            }
        }

        private void Notify(string text, bool persistent = false)
        {
            message = text;
            hideMessage = persistent ? float.PositiveInfinity : Time.unscaledTime + 3;
        }

        private void OnGUI()
        {
            if (Time.unscaledTime < hideMessage)
                GUI.Box(new Rect((Screen.width - 420) * .5f, 20, 420, 32), message);
        }

        private void OnDisable() => Save(false);

        private void OnDestroy()
        {
            if (mountain != null) mountain.Dug -= journal.Add;
        }
    }
}
