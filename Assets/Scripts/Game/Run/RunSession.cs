using System;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>Whether the save file can be continued: there is none, it loads, it is from an older version of the game, or it is there but cannot be loaded.</summary>
    public enum SaveStatus
    {
        None,
        Valid,
        Invalid,
        OldVersion,
    }

    /// <summary>
    /// Holds the active <see cref="RunState"/> across scenes and keeps its save file: it writes on every save point and
    /// deletes the file when the run ends. <see cref="Current"/> is the one session of the game; tests install their own
    /// with a scratch folder (<see cref="Install"/>).
    /// </summary>
    public sealed class RunSession
    {
        private readonly RunContentAsset contentAsset;
        private readonly RunSaveStore store;
        private RunContent content;

        public RunSession(RunContentAsset contentAsset, RunSaveStore store)
        {
            this.contentAsset = contentAsset != null ? contentAsset : throw new ArgumentNullException(nameof(contentAsset));
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>The session of the game, or null before a scene made it with <see cref="Ensure"/>.</summary>
        public static RunSession Current { get; private set; }

        /// <summary>The run being played, or null on the start screen.</summary>
        public RunState Active { get; private set; }

        public RunContentAsset ContentAsset => contentAsset;

        /// <summary>The session of the game; the first call makes it, with the real save folder.</summary>
        public static RunSession Ensure(RunContentAsset contentAsset)
        {
            Current ??= new RunSession(contentAsset, RunSaveStore.ForPlayer());
            return Current;
        }

        /// <summary>Makes <paramref name="session"/> the session of the game (tests). Null clears it.</summary>
        public static void Install(RunSession session)
        {
            Current?.Detach();
            Current = session;
        }

        /// <summary>Starts a new run of a mode and saves it at once, so Continue finds the new run and never an older one.</summary>
        public RunState StartNew(int seed, RunMode mode = RunMode.Shop)
        {
            Detach();
            Active = RunState.Start(Content(), seed, mode);
            Attach();
            store.Write(Active.Save());
            return Active;
        }

        /// <summary>Whether the save file can be continued, by loading it (nothing is kept).</summary>
        public SaveStatus CheckSave()
        {
            if (!store.Exists)
            {
                return SaveStatus.None;
            }

            if (store.TryRead(out RunSaveData data, out string _) && data.version < RunRules.MIN_SUPPORTED_SAVE_VERSION)
            {
                return SaveStatus.OldVersion;
            }

            return TryLoad(out RunState _, out string _) ? SaveStatus.Valid : SaveStatus.Invalid;
        }

        /// <summary>Loads the save as the active run. False (with the reason) when the save cannot be loaded; the active run is unchanged then.</summary>
        public bool TryContinue(out string problem)
        {
            if (!TryLoad(out RunState run, out problem))
            {
                return false;
            }

            Detach();
            Active = run;
            Attach();
            return true;
        }

        /// <summary>Ends the active run as a defeat (which deletes its save, as every run's end does) and lets go of it. Does nothing without an active run.</summary>
        public void Abandon()
        {
            if (Active == null)
            {
                return;
            }

            Active.Abandon();
            Detach();
        }

        /// <summary>Lets go of the active run (back to the start screen). The save file is left as it is.</summary>
        public void Leave()
        {
            Detach();
        }

        private RunContent Content()
        {
            content ??= contentAsset.BuildContent();
            return content;
        }

        private bool TryLoad(out RunState run, out string problem)
        {
            run = null;
            if (!store.TryRead(out RunSaveData data, out problem))
            {
                return false;
            }

            try
            {
                run = RunState.Load(Content(), data);
                return true;
            }
            catch (RunSaveException exception)
            {
                problem = exception.Message;
                return false;
            }
        }

        private void Attach()
        {
            Active.OnSavePoint += Save;
            Active.OnChanged += DeleteSaveWhenOver;
        }

        private void Detach()
        {
            if (Active == null)
            {
                return;
            }

            Active.OnSavePoint -= Save;
            Active.OnChanged -= DeleteSaveWhenOver;
            Active = null;
        }

        private void Save()
        {
            store.Write(Active.Save());
        }

        private void DeleteSaveWhenOver()
        {
            if (Active.Phase == RunPhase.Over)
            {
                store.Delete();
            }
        }

        // Domain reload is off in this project, so the session of an earlier play would otherwise stay.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Install(null);
        }
    }
}
