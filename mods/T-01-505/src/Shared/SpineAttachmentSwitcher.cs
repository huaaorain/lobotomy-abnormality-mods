using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace AbnormalityTemplate
{
    /// <summary>
    /// Switches one Spine slot between region attachments without a compile-time Spine reference.
    /// The generated prefab uses slot "body"; variant names match the atlas regions.
    /// </summary>
    public sealed class SpineAttachmentSwitcher
    {
        private readonly string slotName;
        private object skeleton;
        private MethodInfo setAttachment;
        private string pendingVariant;

        public SpineAttachmentSwitcher(string slotName)
        {
            this.slotName = slotName;
            pendingVariant = "";
        }

        public bool IsBound
        {
            get { return skeleton != null && setAttachment != null; }
        }

        public bool TryBind(CreatureAnimScript animTarget)
        {
            if (IsBound || animTarget == null)
            {
                return IsBound;
            }

            List<Component> components = new List<Component>();
            animTarget.GetComponentsInChildren<Component>(components);
            for (int i = 0; i < components.Count; i++)
            {
                object candidate = ReadSkeleton(components[i]);
                if (candidate == null)
                {
                    continue;
                }

                MethodInfo method = candidate.GetType().GetMethod(
                    "SetAttachment",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new Type[] { typeof(string), typeof(string) },
                    null);

                if (method != null)
                {
                    skeleton = candidate;
                    setAttachment = method;
                    Apply(pendingVariant);
                    return true;
                }
            }
            return false;
        }

        public void SetVariant(string variantName)
        {
            pendingVariant = variantName == null ? "" : variantName;
            Apply(pendingVariant);
        }

        public void Clear()
        {
            skeleton = null;
            setAttachment = null;
        }

        private void Apply(string variantName)
        {
            if (!IsBound || string.IsNullOrEmpty(variantName))
            {
                return;
            }

            try
            {
                setAttachment.Invoke(skeleton, new object[] { slotName, variantName });
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[AbnormalityTemplate] Spine attachment switch failed: " + ex.Message);
                Clear();
            }
        }

        private static object ReadSkeleton(Component component)
        {
            if (component == null)
            {
                return null;
            }

            Type type = component.GetType();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo property = type.GetProperty("skeleton", flags);
            if (property != null)
            {
                object value = property.GetValue(component, null);
                if (value != null)
                {
                    return value;
                }
            }

            FieldInfo field = type.GetField("skeleton", flags);
            if (field != null)
            {
                return field.GetValue(component);
            }
            return null;
        }
    }
}
