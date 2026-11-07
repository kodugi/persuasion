using UnityEngine;
using System.Collections.Generic;

namespace Investigation
{
public class InteractionObj_Map1_Starting_Trigger: InteractionObj
    {
        override public void CheckState()
        {
            base.CheckState();
            UpdateCollider();
        }
        private void UpdateCollider()
        {
            GetComponent<BoxCollider2D>().enabled = state==0;
        }
        override public void variation(List<string> parameters=null)
        {
            state = int.Parse(parameters[0]);
            base.variation();
            UpdateCollider();
        }
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.gameObject.CompareTag("Player") && state == 0) {
                state = 1;
                base.variation();
                UpdateCollider();
                actionExecutor.SetVariation("Map1/Player", new List<string> { "8" });
                actionExecutor.ForceInteraction("Map1/Player");
            }
        }
    }
}
