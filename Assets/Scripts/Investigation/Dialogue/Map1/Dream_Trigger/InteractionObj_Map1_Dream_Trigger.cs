using UnityEngine;
using System.Collections.Generic;

namespace Investigation
{
public class InteractionObj_Map1_Dream_Trigger: InteractionObj
    {
        override public void CheckState()
        {
            base.CheckState();
            UpdateCollider();
        }
        private void UpdateCollider()
        {
            GetComponent<BoxCollider2D>().enabled = state==1;
        }
        override public void variation(List<string> parameters=null)
        {
            state = int.Parse(parameters[0]);
            base.variation();
            UpdateCollider();
        }
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.gameObject.CompareTag("Player") && state == 1) {
                actionExecutor.SetVariation("Map1/Player", new List<string> { "6" });
                actionExecutor.SetVariation("Map1/Dream_Trigger", new List<string> { "2" });
                actionExecutor.StartCutScene("IntoDream");
            }
        }
    }
}
