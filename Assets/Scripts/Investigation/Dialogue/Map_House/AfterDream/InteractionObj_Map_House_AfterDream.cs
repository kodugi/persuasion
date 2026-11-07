using UnityEngine;

namespace Investigation
{
    public class InteractionObj_Map_House_AfterDream : InteractionObj
    {
        private const string BedObjectName = "Map_House/Bed";

        public override string StartInteraction()
        {
            string interactionName = base.StartInteraction();
            if (actionExecutor.FindObject(BedObjectName) != null)
            {
                actionExecutor.SetObjectState(BedObjectName, 1);
            }
            else
            {
                Debug.LogWarning($"Could not change the image for {BedObjectName}.");
            }

            return interactionName;
        }
    }
}
