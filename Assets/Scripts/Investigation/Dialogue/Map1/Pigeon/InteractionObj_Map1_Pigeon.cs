using UnityEngine;
using System.Collections.Generic;


namespace Investigation
{
public class InteractionObj_Map1_Pigeon: InteractionObj
    {
        override public void InventoryItemDraggedOn(string itemName)
        {
            if (itemName == "Inventory_ButterflyNet")
            {
                actionExecutor.SetVariation("Map1/Writer", new List<string> { "PigeonDistracted" });
                actionExecutor.RemoveItem("Inventory_ButterflyNet");
                actionExecutor.ForceInteraction("Map1/Writer");
                actionExecutor.SetProgress("pigeonCaught", true);
                //Temp
                Destroy(gameObject);
            }
            else if (itemName == "Inventory_ButterflyNet_torn")
            {
                actionExecutor.ShowThought("찢어진 잠자리채로는 비둘기를 잡을 수 없다.");
            }
            else if (itemName == "Inventory_FishNet")
            {
                actionExecutor.ShowThought("그물을 던질만큼 가까이 가면 비둘기가 피할 것 같다. 좀 멀리서 잡을 수 있는 방법이 있을까?");
            }
        }
        override public void CheckState()
        {
            base.CheckState();
            progressManager.TryGet("pigeonCaught", out object pigeonCaught);
            if(pigeonCaught != null && ((bool)pigeonCaught)==true)
            {
                Destroy(gameObject);
            }
        }
    }
}
