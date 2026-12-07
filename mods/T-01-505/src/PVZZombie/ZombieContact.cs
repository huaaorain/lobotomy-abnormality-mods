using UnityEngine;
using Spine.Unity.Modules;

namespace AbnormalityTemplate
{
    internal static class ZombieContact
    {
        public static bool Touches(CreatureModel zombie, WorkerModel worker)
        {
            MovableObjectNode from = zombie.GetMovableNode();
            MovableObjectNode to = worker.GetMovableNode();
            if (from.GetPassage() == null || from.GetPassage() != to.GetPassage())
                return false;
            ChildCreatureModel child = zombie as ChildCreatureModel;
            CreatureUnit actor = child == null ? zombie.Unit : child.Unit;
            WorkerUnit victim = worker.GetWorkerUnit();
            if (actor == null || actor.animTarget == null || victim == null || victim.spineRenderer == null)
                return false;
            var body = actor.animTarget.GetComponent<MeshRenderer>();
            var other = victim.spineRenderer.GetComponent<MeshRenderer>();
            if (body == null || !body.enabled || !body.gameObject.activeInHierarchy)
                return false;
            // Spine has already trimmed the atlas region and applied the current
            // pose, facing and scene scale. Render depth is unrelated to contact.
            Bounds a = body.bounds;
            if (a.size.x <= 0f || a.size.y <= 0f)
                return false;
            // Fixed movement can advance before the next render update, e.g. at a teleport.
            a.center += zombie.GetCurrentViewPosition() - actor.transform.position;
            Vector3 offset = worker.GetCurrentViewPosition() - victim.transform.position;
            bool hit = Overlaps(a, other, offset);
            if (!hit)
            {
                // Vanilla employees render their Spine slots in separate meshes;
                // their main renderer is commonly disabled even while on screen.
                var separator = victim.spineRenderer.GetComponent<SkeletonRenderSeparator>();
                if (separator != null && separator.enabled)
                    foreach (var part in separator.partsRenderers)
                        if (part != null && Overlaps(a, part.MeshRenderer, offset))
                        {
                            hit = true;
                            break;
                        }
            }
            return hit && ((from.currentNode != null && from.currentNode == to.currentNode) ||
                           (from.currentEdge != null && from.currentEdge == to.currentEdge) ||
                           MovableObjectNode.CheckConnectedInPassage(from, to));
        }

        private static bool Overlaps(Bounds a, Renderer part, Vector3 offset)
        {
            if (part == null || !part.enabled || !part.gameObject.activeInHierarchy)
                return false;
            Bounds b = part.bounds;
            b.center += offset;
            return b.size.x > 0f && b.size.y > 0f &&
                   a.min.x <= b.max.x && b.min.x <= a.max.x &&
                   a.min.y <= b.max.y && b.min.y <= a.max.y;
        }
    }
}
