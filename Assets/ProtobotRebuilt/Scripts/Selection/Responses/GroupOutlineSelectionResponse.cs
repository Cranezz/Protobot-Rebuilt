using System;
using System.Collections.Generic;
using Protobot.Outlining;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.SelectionSystem {
    public class GroupOutlineSelectionResponse : SelectionResponse {
        [SerializeField] public SelectionObjectLink selectionObjectLink;

        private List<GameObject> outlinedObjs = new();
        
        public override bool RespondOnlyToSelectors => false;

        public void SetSelectionDisplay() {
            if (selectionObjectLink.active) {
                // V2 (build 161): redrawn on every undo step, so take the old outlines off first (the group changes).
                ClearDisplay();
                SetDisplay(selectionObjectLink.obj);
            }
        }

        public void SetDisplay(GameObject obj) {
            if (obj == null) return;
            var connectedObjs = obj.GetMovingGroup(false);   // V2 (build 189): the shafts that move with it too

            for (int i = 0; i < connectedObjs.Count; i++) {
                GameObject connectedObj = connectedObjs[i];
                // V2 (build 147): the part clicked gets the strong blue (color 0); what it's grouped with the lighter one.
                if (connectedObj == obj) continue;

                // V2 (build 165, the owner: the group's line much thinner, so the part that's selected stands out)
                connectedObj.EnableOutline(1, thin: true);
                outlinedObjs.Add(connectedObj);
            }
            obj.EnableOutline(0);
            outlinedObjs.Add(obj);
            Interface.SelectionTint.Show(obj);   // V2 (build 165): and a blue hue on the part itself
        }

        public void ClearDisplay() {
            for (int i = 0; i < outlinedObjs.Count; i++) {
                // V2 (build 161): a part deleted while outlined is gone (NullReferenceException on every click).
                if (outlinedObjs[i] == null) continue;
                outlinedObjs[i].DisableOutline();
            }
            outlinedObjs.Clear();
            Interface.SelectionTint.Show(null);   // V2 (build 165)
        }

        public override void OnSet(ISelection selection) {
            SetDisplay(selection.gameObject);
        }

        public override void OnClear(ClearInfo clearInfo) {
            ClearDisplay();
        }

        private void OnEnable() {
            StateSystem.OnChangeState += SetSelectionDisplay;
        }

        private void OnDisable() {
            StateSystem.OnChangeState -= SetSelectionDisplay;
        }
    }
}