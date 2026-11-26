using GTA;
using GTA.Native;

namespace OnlineCharacterWheelSwitch.Logic
{
    /// <summary>
    /// Applies MP Freemode ped appearance, heritage, micro-morph face features, hair, overlays,
    /// and starter outfits using GTA V Enhanced native calls.
    /// </summary>
    public static class PedAppearanceApplier
    {
        public static readonly string[] OutfitPresetNames =
        {
            "Casual Street",
            "Smart Boutique",
            "Nightlife Jacket",
            "Sporty"
        };

        public static void ApplyToPed(Ped ped, SandboxCharacterProfile p)
        {
            if (ped == null || !ped.Exists() || p == null)
                return;

            // 1. Heritage / Head Blend
            Function.Call(
                Hash.SET_PED_HEAD_BLEND_DATA,
                ped.Handle,
                p.MomIndex,
                p.DadIndex,
                0,
                p.MomIndex,
                p.DadIndex,
                0,
                p.ShapeMix,
                p.SkinMix,
                0.0f,
                false);

            // 2. Eye color
            Function.Call(Hash.SET_HEAD_BLEND_EYE_COLOR, ped.Handle, p.EyeColor);

            // 3. Micro-morph face features
            Function.Call(Hash.SET_PED_MICRO_MORPH, ped.Handle, 0, p.NoseWidth);
            Function.Call(Hash.SET_PED_MICRO_MORPH, ped.Handle, 2, p.NoseLength);
            Function.Call(Hash.SET_PED_MICRO_MORPH, ped.Handle, 13, p.JawWidth);
            Function.Call(Hash.SET_PED_MICRO_MORPH, ped.Handle, 15, p.ChinLength);
            Function.Call(Hash.SET_PED_MICRO_MORPH, ped.Handle, 9, p.CheekboneWidth);
            Function.Call(Hash.SET_PED_MICRO_MORPH, ped.Handle, 12, p.LipThickness);

            // 4. Hair style & tint
            Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped.Handle, 2, p.HairStyle, 0, 0);
            Function.Call(Hash.SET_PED_HAIR_TINT, ped.Handle, p.HairColor, p.HairHighlight);

            // 5. Eyebrows (overlay 2) & Facial Hair (overlay 1)
            if (p.EyebrowStyle >= 0)
            {
                Function.Call(Hash.SET_PED_HEAD_OVERLAY, ped.Handle, 2, p.EyebrowStyle, 1.0f);
                Function.Call(Hash.SET_PED_HEAD_OVERLAY_TINT, ped.Handle, 2, 1, p.HairColor, p.HairColor);
            }
            if (p.BeardStyle >= 0)
            {
                Function.Call(Hash.SET_PED_HEAD_OVERLAY, ped.Handle, 1, p.BeardStyle, 1.0f);
                Function.Call(Hash.SET_PED_HEAD_OVERLAY_TINT, ped.Handle, 1, 1, p.HairColor, p.HairColor);
            }
            else
            {
                Function.Call(Hash.SET_PED_HEAD_OVERLAY, ped.Handle, 1, 255, 0.0f);
            }

            // 6. Starter outfit
            ApplyOutfitPreset(ped, p.Gender, p.OutfitPresetIndex);
        }

        public static void ApplyOutfitPreset(Ped ped, string gender, int presetIndex)
        {
            if (ped == null || !ped.Exists())
                return;

            bool isFemale = gender == "F";
            int idx = ((presetIndex % OutfitPresetNames.Length) + OutfitPresetNames.Length) % OutfitPresetNames.Length;

            if (!isFemale)
            {
                switch (idx)
                {
                    case 0: // Casual Street
                        SetComp(ped, 3, 0, 0);   // Torso
                        SetComp(ped, 8, 15, 0);  // Undershirt
                        SetComp(ped, 11, 1, 0);  // Top (hoodie/casual)
                        SetComp(ped, 4, 1, 0);   // Jeans
                        SetComp(ped, 6, 1, 0);   // Sneakers
                        break;
                    case 1: // Smart Boutique
                        SetComp(ped, 3, 4, 0);
                        SetComp(ped, 8, 31, 0);
                        SetComp(ped, 11, 10, 0); // Blazer
                        SetComp(ped, 4, 10, 0);  // Slacks
                        SetComp(ped, 6, 10, 0);  // Dress shoes
                        break;
                    case 2: // Nightlife Jacket
                        SetComp(ped, 3, 1, 0);
                        SetComp(ped, 8, 15, 0);
                        SetComp(ped, 11, 37, 0); // Leather jacket
                        SetComp(ped, 4, 4, 0);
                        SetComp(ped, 6, 7, 0);
                        break;
                    default: // Sporty
                        SetComp(ped, 3, 5, 0);
                        SetComp(ped, 8, 15, 0);
                        SetComp(ped, 11, 5, 0);
                        SetComp(ped, 4, 5, 0);
                        SetComp(ped, 6, 8, 0);
                        break;
                }
            }
            else
            {
                switch (idx)
                {
                    case 0: // Casual Street
                        SetComp(ped, 3, 14, 0);
                        SetComp(ped, 8, 15, 0);
                        SetComp(ped, 11, 3, 0);
                        SetComp(ped, 4, 1, 0);
                        SetComp(ped, 6, 1, 0);
                        break;
                    case 1: // Smart Boutique
                        SetComp(ped, 3, 6, 0);
                        SetComp(ped, 8, 38, 0);
                        SetComp(ped, 11, 7, 0);
                        SetComp(ped, 4, 6, 0);
                        SetComp(ped, 6, 6, 0);
                        break;
                    case 2: // Nightlife Jacket
                        SetComp(ped, 3, 3, 0);
                        SetComp(ped, 8, 15, 0);
                        SetComp(ped, 11, 10, 0);
                        SetComp(ped, 4, 4, 0);
                        SetComp(ped, 6, 3, 0);
                        break;
                    default: // Sporty
                        SetComp(ped, 3, 15, 0);
                        SetComp(ped, 8, 15, 0);
                        SetComp(ped, 11, 5, 0);
                        SetComp(ped, 4, 10, 0);
                        SetComp(ped, 6, 4, 0);
                        break;
                }
            }
        }

        private static void SetComp(Ped ped, int componentId, int drawable, int texture)
        {
            Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped.Handle, componentId, drawable, texture, 0);
        }
    }
}
