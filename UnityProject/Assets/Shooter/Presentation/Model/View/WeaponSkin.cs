#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Presentation.View
{
    /// <summary>
    /// ADR-150: one weapon palette slot a skin re-dresses with a pinned PBR set (ADR-124 art track): colour, OpenGL normal
    /// and the roughness file that imports as the packed Lit mask (metalness folded in when the set has one).
    /// </summary>
    public readonly struct WeaponSkinSlot
    {
        /// <summary>Weapon palette slot (ProductSurfaceMaterial.WeaponFinishes order: 6 is the gold plating).</summary>
        public int Slot { get; }
        /// <summary>Resources path prefix of the set's files (<c>&lt;prefix&gt;_Color</c>, <c>_NormalGL</c>, <c>_Roughness</c>).</summary>
        public string Textures { get; }
        /// <summary>Weapon meshes carry metre UVs: one texture repeat covers this many metres.</summary>
        public float TileMeters { get; }
        /// <summary>Linear multiplier on the colour map (1,1,1 keeps the set's own colour).</summary>
        public Float3 Tint { get; }
        /// <summary>Scale on the mask's smoothness (1 - roughness).</summary>
        public float Smoothness { get; }
        public float BumpScale { get; }

        public WeaponSkinSlot(int slot, string textures, float tileMeters, Float3 tint, float smoothness, float bumpScale)
        {
            if (slot < 0) throw new ArgumentOutOfRangeException(nameof(slot));
            if (!(tileMeters > 0f)) throw new ArgumentOutOfRangeException(nameof(tileMeters));
            if (!(smoothness >= 0f && smoothness <= 1f)) throw new ArgumentOutOfRangeException(nameof(smoothness));
            Slot = slot; Textures = textures ?? throw new ArgumentNullException(nameof(textures));
            TileMeters = tileMeters; Tint = tint; Smoothness = smoothness; BumpScale = bumpScale;
        }

        public string ColorTexture => Textures + "_Color";
        public string NormalTexture => Textures + "_NormalGL";
        public string MaskTexture => Textures + "_Roughness";
    }

    /// <summary>ADR-150: a named weapon skin (Content/WeaponSkins/&lt;id&gt;.skin.json): palette slots it re-dresses.</summary>
    public sealed class WeaponSkinDefinition
    {
        public string Id { get; }
        public IReadOnlyList<WeaponSkinSlot> Slots { get; }

        public WeaponSkinDefinition(string id, WeaponSkinSlot[] slots)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            if (slots == null || slots.Length == 0) throw new ArgumentException("A skin re-dresses at least one slot.", nameof(slots));
            for (int i = 0; i < slots.Length; i++)
                for (int j = 0; j < i; j++)
                    if (slots[i].Slot == slots[j].Slot) throw new ArgumentException("Slot " + slots[i].Slot + " listed twice.", nameof(slots));
            Slots = (WeaponSkinSlot[])slots.Clone();
        }

        public bool TryGetSlot(int slot, out WeaponSkinSlot skin)
        {
            for (int i = 0; i < Slots.Count; i++)
                if (Slots[i].Slot == slot) { skin = Slots[i]; return true; }
            skin = default;
            return false;
        }
    }

    /// <summary>
    /// ADR-150 weapon skins and which packaged weapon mesh wears each (<c>WeaponSkins.g.cs</c>, from the weapon
    /// definitions' <c>visual.skin</c>). Keyed by mesh so first and third person, every LOD and the magazine match.
    /// </summary>
    public static partial class WeaponSkins
    {
        public static readonly IReadOnlyList<WeaponSkinDefinition> All = CreateGeneratedSkins();
        private static readonly (string meshKey, string skin)[] MeshSkins = CreateGeneratedMeshSkins();

        public static WeaponSkinDefinition? Get(string id)
        {
            for (int i = 0; i < All.Count; i++)
                if (string.Equals(All[i].Id, id, StringComparison.Ordinal)) return All[i];
            return null;
        }

        /// <summary>The skin the packaged weapon mesh <paramref name="meshKey"/> wears, or null for the factory palette.</summary>
        public static WeaponSkinDefinition? ForMeshKey(string meshKey)
        {
            for (int i = 0; i < MeshSkins.Length; i++)
                if (string.Equals(MeshSkins[i].meshKey, meshKey, StringComparison.Ordinal))
                    return Get(MeshSkins[i].skin) ?? throw new InvalidOperationException("Unknown weapon skin " + MeshSkins[i].skin);
            return null;
        }
    }
}
