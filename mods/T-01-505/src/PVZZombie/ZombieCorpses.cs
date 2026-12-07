using System.Collections.Generic;

namespace AbnormalityTemplate
{
    internal sealed class ZombieCorpses
    {
        // Every source shares the same native bodies. A normal zombie kill already
        // promised to the eight-second incubation must not also feed another fog.
        internal static readonly HashSet<WorkerModel> Incubating = new HashSet<WorkerModel>();
        internal readonly List<MovableObjectNode> Available = new List<MovableObjectNode>();
        internal readonly Dictionary<WorkerModel, MovableObjectNode> Local = new Dictionary<WorkerModel, MovableObjectNode>();

        internal void FindInPassage(PassageObjectModel passage)
        {
            Local.Clear();
            if (passage != null)
                Read(passage, false);
        }

        internal void FindOnMap()
        {
            Available.Clear();
            foreach (var passage in MapGraph.instance.GetPassageObjectList())
                Read(passage, true);
        }

        private void Read(PassageObjectModel passage, bool wholeMap)
        {
            // This is the game's corpse registry, also used by native corpse eaters.
            foreach (var position in passage.GetDeletedUnits())
            {
                var worker = position == null ? null : position.GetUnit() as WorkerModel;
                if (!(worker is AgentModel || worker is OfficerModel) || !worker.IsDead() ||
                    position.GetPassage() != passage || Incubating.Contains(worker))
                    continue;
                var view = worker.GetWorkerUnit();
                if (view == null || !view.gameObject.activeInHierarchy)
                    continue;
                if (wholeMap)
                    Available.Add(position);
                else
                    Local[worker] = position;
            }
        }

        internal void Clear()
        {
            Local.Clear();
            Available.Clear();
        }

        internal static void Consume(WorkerModel worker, MovableObjectNode deathPosition)
        {
            var passage = deathPosition.GetPassage();
            if (passage != null)
                passage.RemoveDeletedUnit(worker.GetMovableNode());
            var view = worker.GetWorkerUnit();
            if (view != null && worker.IsDead())
                view.gameObject.SetActive(false);
        }
    }
}
