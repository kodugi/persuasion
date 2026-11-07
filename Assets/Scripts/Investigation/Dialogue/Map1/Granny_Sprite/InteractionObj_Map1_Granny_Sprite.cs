using UnityEngine;
using System.Collections.Generic;

namespace Investigation
{
public class InteractionObj_Map1_Granny_Sprite: InteractionObj
    {
        override public void CheckState()
        {
            if(progressManager.TryGet("Map1/Cavestate", out object result))
            {
                int caveState = (int)result;
                if(caveState == 2) return;
            }
            Destroy(gameObject);
        }
    }
}
