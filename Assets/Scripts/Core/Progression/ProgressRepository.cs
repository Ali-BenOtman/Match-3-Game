using System;

namespace Match3.Core
{
    /// <summary>
    /// Loads and saves PlayerProgress through an IProgressStore. Nothing is kept in memory between
    /// scenes: each screen loads the progress it needs, changes it, and saves it straight away.
    /// A missing or damaged save simply gives fresh progress.
    /// </summary>
    public sealed class ProgressRepository
    {
        private readonly IProgressStore store;
        private readonly ProgressionPlan plan;

        public ProgressRepository(IProgressStore store, ProgressionPlan plan)
        {
            if (store == null) throw new ArgumentNullException("store");
            if (plan == null) throw new ArgumentNullException("plan");
            this.store = store;
            this.plan = plan;
        }

        public ProgressionPlan Plan { get { return plan; } }

        public PlayerProgress Load()
        {
            PlayerProgress progress;
            if (ProgressSerializer.TryDeserialize(store.Load(), plan, out progress)) return progress;
            return new PlayerProgress(plan);
        }

        public void Save(PlayerProgress progress)
        {
            if (progress == null) throw new ArgumentNullException("progress");
            store.Save(ProgressSerializer.Serialize(progress));
        }
    }
}
