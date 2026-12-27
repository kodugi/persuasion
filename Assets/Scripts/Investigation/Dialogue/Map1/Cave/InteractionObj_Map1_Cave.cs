using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Investigation
{
    public class InteractionObj_Map1_Cave: InteractionObj_Map1_Houses
    {
        bool canEndQuestioning = false;
        override protected void Starter()
        {
            base.Starter();
            isHidingMode = false;
            manuallyTouchable = true;
            SetFaceVisible(state == 2);
        }
        override public void CheckState()
        {
            base.CheckState();
            switch (state)
            {
                case 1:
                    manuallyTouchable = true;
                    break;
                case 2: 
                    manuallyTouchable = true;
                    SetFaceVisible(true);
                    break;
                case 3: 
                    manuallyTouchable = true;
                    break;
            }
        }
        override public void variation(List<string> parameters = null)
        {
            List<string> newParam = new List<string>();
            foreach(string parameter in parameters)
            {
                switch (parameter)
                {
                    case "visible":
                        state=1;
                        manuallyTouchable = true;
                        break;
                    case "knock":
                        newParam.Add("faceOn");
                        break;
                    case "Met":
                        state=2;
                        break;
                    case "Resolved":
                        state=3;
                        break;
                    case "askedAboutSister":
                        canEndQuestioning = true;
                        break;
                    case "endQuestioning":
                        if(canEndQuestioning) {
                            actionExecutor.ChangeDialogueImage("LD_Player_10A", 0);
                            actionExecutor.JumpDialogue("61");
                        }
                        else {
                            actionExecutor.ChangeDialogueImage("LD_Player_2A", 0);
                            actionExecutor.JumpDialogue("59");
                        }
                        break;
                }
            }
            base.variation(newParam); // faceOn/Off, DoorCTRL, firstTalkDone(Not Used)
        }
    }
}
