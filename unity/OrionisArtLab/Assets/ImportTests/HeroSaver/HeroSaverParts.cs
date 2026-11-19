using System;
using UnityEngine;

namespace Orionis.ImportTests
{
    [Serializable]
    public sealed class HeroSaverVariant
    {
        public string label;
        public GameObject[] objects;
    }

    [Serializable]
    public sealed class HeroSaverSlot
    {
        public string label;
        public HeroSaverVariant[] variants;
        public int selected;
    }

    [Serializable]
    public sealed class HeroSaverLegWeights
    {
        public SkinnedMeshRenderer[] renderers;
        public Mesh[] original, corrected;
        public GameObject[] boots;

        public void Apply(int selection)
        {
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMesh = selection == 0 ? original[i] : corrected[i];
            foreach (var boot in boots) boot.SetActive(selection != 2);
        }
    }

    [Serializable]
    public sealed class HeroSaverGrip
    {
        public int hand, variant;
        public Transform pivot;
        public Vector3 rotation;

        public void Apply() => pivot.localRotation = Quaternion.Euler(rotation);
    }

    public sealed class HeroSaverParts : MonoBehaviour
    {
        public HeroSaverSlot[] slots;
        public HeroSaverLegWeights legs;
        public HeroSaverGrip[] grips;
        public SkinnedMeshRenderer[] replacedHeldItems;
        public string[] exportSets;
        public string[] exportWarnings;

        public HeroSaverGrip GetGrip(int hand, int variant)
        {
            if (grips == null || grips.Length < 4 || variant == 2) return null;
            if (variant < 2) return grips[hand * 2 + variant];
            foreach (var grip in grips)
                if (grip.hand == hand && grip.variant == variant) return grip;
            return null;
        }

        public void SelectExport(int index)
        {
            Select(0, index + 2); Select(1, index + 3);
            Select(4, index + 3); Select(5, index + 3);
            if (slots.Length >= 12)
            {
                Select(9, index + 1); Select(10, index + 1); Select(11, index + 1);
                Select(7, 1); // Leave the hair/face visible for appearance review.
            }
        }

        public void Select(int slot, int variant)
        {
            slots[slot].selected = variant;
            Apply();
        }

        public void Apply()
        {
            foreach (var slot in slots)
                for (int i = 0; i < slot.variants.Length; i++)
                    foreach (var part in slot.variants[i].objects)
                        if (part) part.SetActive(i == slot.selected);
            if (legs != null && legs.renderers != null && legs.renderers.Length > 0) legs.Apply(slots[2].selected);
            if (grips != null) foreach (var grip in grips) grip.Apply();
            if (replacedHeldItems != null)
                foreach (var item in replacedHeldItems) if (item) item.gameObject.SetActive(false);
        }
    }
}
