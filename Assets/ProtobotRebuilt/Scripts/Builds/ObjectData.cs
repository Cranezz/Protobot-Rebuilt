using UnityEngine;
using System.Collections;
using System;
using UnityEngine.Serialization;

namespace Protobot.Builds {
    [Serializable]
    public class ObjectData {
        public double xPos, yPos, zPos;
        public double xRot, yRot, zRot;
        public double rColor, gColor, bColor;
        public string states;
        // V2: every color of a part made of several (motors, wheels...), "RRGGBB,RRGGBB,..." (empty: one color).
        [System.Runtime.Serialization.OptionalField] public string colors;
        [FormerlySerializedAs("meshId")] public string partId;
        // V2 (build 97): the part's lasting id (SavedObject.uid, Builds/Timeline); 0 in older files.
        [System.Runtime.Serialization.OptionalField] public int uid;
        public Vector3 GetPos() => new Vector3((float)xPos, (float)yPos, (float)zPos);
        public Quaternion GetRot() => Quaternion.Euler((float)xRot, (float)yRot, (float)zRot);
        public Color GetColor() => new Color((float)rColor, (float)gColor, (float)bColor, 1);

        public override bool Equals(object obj) {
            var data = obj as ObjectData;
            
            if (data.GetPos() != GetPos()) return false;
            if (data.GetRot() != GetRot()) return false;
            if (data.partId != partId) return false;

            return true;
        }
    }
}