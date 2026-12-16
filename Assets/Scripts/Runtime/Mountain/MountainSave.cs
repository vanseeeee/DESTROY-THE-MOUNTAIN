using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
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
        private Task pending;
        private int pendingCount, pendingRevision;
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
        [UnityEditor.MenuItem("Tools/Destroy the Mountain/Test save recovery (Play Mode)")]
        private static void CheckSaveRecovery()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            string file = Path.Combine(Application.temporaryCachePath, Guid.NewGuid()+".dtm");
            var root = new GameObject("Temporary autosave test");
            try
            {
                var world = root.AddComponent<DestructibleMountain>();
                var save = root.AddComponent<MountainSave>();
                save.BindTestWorld(world);
                save.path = file;
                save.writable = true;
                world.Inventory.Collect(new[]{10,0,0,0,0,0,0});
                save.BeginAutosave();
                world.Inventory.Sell(world.Balance);
                save.Save(true);
                DigJournal.Read(file,world.Seed,out var latest);
                if (latest.Load!=0 || latest.Coins!=10) throw new Exception("F5 lost the latest sale.");
                var bytes = File.ReadAllBytes(file);
                bytes[0] ^= 1;
                File.WriteAllBytes(file,bytes);
                try
                {
                    DigJournal.Read(file,world.Seed,out _);
                    throw new Exception("Damaged save accepted.");
                }
                catch (InvalidDataException) { }
                DigJournal.Read(file+".bak",world.Seed,out var backup);
                if (backup.Load!=10 || backup.Coins!=0) throw new Exception("Inconsistent autosave snapshot.");
                Debug.Log("Save OK. F5, concurrent sale, corruption detection and backup.");
            }
            finally
            {
                root.SetActive(false);
                Destroy(root);
                File.Delete(file);
                File.Delete(file+".bak");
                File.Delete(file+".tmp");
            }
        }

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

        private float clock;
        private void Update()
        {
            if (pending != null && pending.IsCompleted) FinishSave();
            if (Visiting || !writable) return;
            if (finishRequested && pending==null)
            {
                finishRequested=false;
                if (Changed) BeginAutosave();
                nextSave=Time.unscaledTime+60;
            }
            if (MenuVisible) return;
            if (mountain.RemovedSamples<mountain.InitialSamples)
            {
                clock+=Time.deltaTime;
                while (clock>=1f) { mountain.Inventory.Second(); clock-=1f; }
            }
            bool manual = Keyboard.current?.f5Key.wasPressedThisFrame == true;
            if (!manual && Time.unscaledTime < nextSave) return;
            if (manual) Save(true);
            else if (pending == null && Changed) BeginAutosave();
            nextSave = Time.unscaledTime + 60;
        }

        internal void SaveFinish()
        {
            if (Visiting || !writable) return;
            // Keep the final frame responsive even if a periodic save is in flight.
            nextSave=0;
            finishRequested=true;
        }

        private bool finishRequested;
        private bool Changed => journal.Count != savedCount || mountain.Inventory.Revision != savedRevision;

        private void BeginAutosave()
        {
            // Snapshot both parts on the same frame. The worker owns its copy and
            // never dereferences a scene object or a mutable gameplay collection.
            var commands = journal.ToArray();
            string destination = path;
            int seed = mountain.Seed;
            using var buffer = new MemoryStream(MiningState.SaveBytes);
            using var writer = new BinaryWriter(buffer);
            mountain.Inventory.Write(writer);
            writer.Flush();
            byte[] inventory = buffer.ToArray();
            pendingCount = commands.Length;
            pendingRevision = mountain.Inventory.Revision;
            pending = Task.Run(() =>
            {
                using var reader = new BinaryReader(new MemoryStream(inventory));
                DigJournal.Write(destination, seed, commands, MiningState.Read(reader, inventory.Length));
            });
        }

        private void FinishSave()
        {
            if (pending == null) return;
            try
            {
                pending.GetAwaiter().GetResult();
                savedRevision = pendingRevision;
                savedCount = pendingCount;
                HasWorld = true;
            }
            catch (Exception error)
            {
                // Leave the previous revision dirty so F5 or the next autosave retries.
                Notify("Не удалось автоматически сохранить гору");
                Debug.LogError($"Cannot autosave {path}. {error}");
            }
            finally { pending = null; }
        }

        private void Save(bool manual)
        {
            if (Visiting || !writable) return;
            // F5, joining another world and shutdown must serialize with the writer.
            FinishSave();
            if (!Changed)
            {
                if (manual) Notify("Нет новых изменений");
                return;
            }
            try
            {
                DigJournal.Write(path, mountain.Seed, journal, mountain.Inventory);
                HasWorld = true;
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
