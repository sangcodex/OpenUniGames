using System;
using UnityEngine;

namespace OpenCampus.Embodiment
{
    // Positions and linear dimensions are fractions of the actor's standing
    // height, in the actor's bind axes. Keep socket-local roll out of the data.
    [Serializable]
    internal sealed class AccessoryFit
    {
#pragma warning disable CS0649 // JsonUtility populates the fields from AccessoryFits.json.
        [Serializable]
        internal struct Influence
        {
            public string joint;
            public float weight;
        }

        [Serializable]
        internal struct Placement
        {
            public Vector3 offset;
            public Vector3 euler;
            public float size;
            public Influence[] contact;
        }

        [Serializable]
        sealed class Catalog
        {
            public AccessoryFit[] profiles = Array.Empty<AccessoryFit>();
        }

        static Catalog _catalog;
        public string id;
        public string rig;
        public Placement hat;
        public Placement sign;
        public Placement glasses;
        public Placement backpack;
        public Placement scarf;
        public Vector3 temple;
        public Vector3 rightHand;
        public float neckDepth;
        public float seatedDepth;
        public Vector3 raisedSign;
        public Vector3 tailRest;
        public bool flank;
#pragma warning restore CS0649

        internal static AccessoryFit Find(string actorId, Transform[] nodes)
        {
            if (string.IsNullOrEmpty(actorId)) return null;
            string rigName = null;
            foreach (Transform node in nodes)
            {
                if (node.name == "CampusRig" || node.name == "ActorArmature")
                {
                    rigName = node.name;
                    break;
                }
            }
            if (rigName == null) return null;

            if (_catalog == null)
            {
                TextAsset asset = Resources.Load<TextAsset>("AccessoryFits");
                _catalog = asset != null ? JsonUtility.FromJson<Catalog>(asset.text) : new Catalog();
            }
            foreach (AccessoryFit fit in _catalog.profiles)
            {
                if (fit.id == actorId && fit.rig == rigName) return fit;
            }
            return null;
        }

        internal bool TryPlacement(string accessoryId, out Placement placement)
        {
            placement = accessoryId switch
            {
                "naiwa.mortarboard" => hat,
                "naiwa.check_sign" => sign,
                "naiwa.sunglasses" => glasses,
                "gear.backpack" => backpack,
                "gear.scarf" => scarf,
                _ => default
            };
            return placement.size > 0f;
        }
    }
}
