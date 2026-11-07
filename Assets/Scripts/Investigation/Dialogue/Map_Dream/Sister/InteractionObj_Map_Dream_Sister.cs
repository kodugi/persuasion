using UnityEngine;

namespace Investigation
{
    public class InteractionObj_Map_Dream_Sister : InteractionObj
    {
        private bool dialogueTriggered;

        public override string StartInteraction()
        {
            base.StartInteraction();
            return "Map_Dream/Sister";
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (!dialogueTriggered && collision.gameObject.CompareTag("Player"))
            {
                dialogueTriggered = true;
                actionExecutor.ForceInteractionWhenAvailable("Map_Dream/SisterApproach");
            }
        }
    }
}
