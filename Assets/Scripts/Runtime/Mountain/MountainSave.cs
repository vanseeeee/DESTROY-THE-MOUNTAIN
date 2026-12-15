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
        private MiningState localInventory;
        internal bool Visiting => localInventory!=null;
        internal DestructibleMountain World => mountain;
        internal IReadOnlyList<DigCommand> Journal => journal;
        internal void Visit(List<DigCommand> commands,MiningState inventory)
        {
            // Flush local changes when joining from pause, before guest writes are disabled.
            Save(false);
            localInventory=mountain.Inventory;
            mountain.Dug-=journal.Add;
            mountain.SwitchWorld(commands,inventory);
        }

        internal void Leave()
        {
            if (!Visiting) return;
            mountain.SwitchWorld(journal,localInventory);
            mountain.Dug+=journal.Add;
            localInventory=null;
        }

        internal bool MenuVisible { get; set; }
        internal bool HasWorld { get; private set; }
        internal bool ReadOnly => !writable;
        internal string MenuStatus => HasWorld
            ? $"{(writable ? "Одиночная игра" : "Резервная копия")}   /   {100d*mountain.RemovedSamples/Math.Max(1,mountain.InitialSamples):0.#####}% добыто"
            : "Одиночная игра";

#if UNITY_EDITOR
        internal void BindTestWorld(DestructibleMountain world)
        {
            enabled=false;
            mountain=world;
            mountain.Dug+=journal.Add;
        }
#endif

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
                    HasWorld = true;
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
                HasWorld = true;
                Notify("Загружена резервная копия. Сохранение отключено.", true);
            }
            catch (Exception error) when (IsFileError(error)) { Debug.LogError(error); }
        }

        private static bool IsFileError(Exception e) =>
            e is IOException || e is UnauthorizedAccessException || e is InvalidDataException;

        private void Update()
        {
            if (Visiting || MenuVisible || !writable) return;
            bool manual = Keyboard.current?.f5Key.wasPressedThisFrame == true;
            if (!manual && Time.unscaledTime < nextSave) return;
            Save(manual);
            nextSave = Time.unscaledTime + 60;
        }

        private void Save(bool manual)
        {
            if (Visiting || !writable) return;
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
            if (!MenuVisible && Time.unscaledTime < hideMessage)
                GUI.Box(new Rect((Screen.width - 420) * .5f, 20, 420, 32), message);
        }

        private void OnDisable() => Save(false);

        private void OnDestroy()
        {
            if (mountain != null) mountain.Dug -= journal.Add;
        }
    }
}
