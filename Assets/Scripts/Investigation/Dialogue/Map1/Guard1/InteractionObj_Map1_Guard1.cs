using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Investigation
{
public class InteractionObj_Map1_Guard1: InteractionObj
    {
        [SerializeField] private float moveSpeed = 5f;
        private bool chasing = false;
        private AsyncOperationHandle<RuntimeAnimatorController> animatorHandle;
        private Animator animator;
        AudioClip footstepSound=null;
        AsyncOperationHandle<AudioClip> footstepSoundHandle;
        protected override void Starter()
        {
            StartCoroutine(LoadAnim());
        }

        IEnumerator LoadAnim()
        {
            var handle =
                Addressables.LoadAssetAsync<RuntimeAnimatorController>("Map1_Guard_Animator");

            yield return handle;

            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                animator = gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = handle.Result;
                animatorHandle = handle;
            }
            else
            {
                Debug.LogError("Failed to load Animator Controller");
            }
        }
        void Update()
        {
            if(chasing) {
                transform.position = Vector3.MoveTowards(transform.position,playerController.transform.position,moveSpeed * Time.deltaTime);
                actionExecutor.SetPlayerMovement(false);

            }
        }
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.gameObject.CompareTag("Player") && chasing) {
                chasing = false;
                animator.SetBool("Running", false);
                actionExecutor.ForceInteraction(obj_name);
                actionExecutor.SetVariation("Map1/Guard1", new List<string> { "Pull" });
                SaveCurrPos();
            }
        }
        override public void variation(List<string> parameters)
        {
            foreach(string parameter in parameters)
            {
                switch (parameter)
                {
                    case "Chase":
                        if(state ==0) {
                            chasing = true;
                            animator.SetBool("Running", true);
                            PlayFootstepSound();
                        }
                        break;
                    case "Caught":
                        state = 1;
                        break;
                    case "Met":
                        state = 2;
                        break;
                    case "Pull":
                        animator.enabled = false;
                        FadeSwitch(0,4, 0, 0f);
                        actionExecutor.FadePlayer(false, 0f);
                        if (animatorHandle.IsValid())
                        {
                            Addressables.Release(animatorHandle);
                        }
                        break;
                    case "Throw":
                        FadeSwitch(4,3, 0, 0f);
                        break;
                }
            }
            base.variation();
        }
         void PlayFootstepSound()
        {
            StartCoroutine(PlayFootstepSoundC());
        }
        IEnumerator PlayFootstepSoundC()
        {
            if (footstepSound == null)
            {
                footstepSoundHandle=Addressables.LoadAssetAsync<AudioClip>("audio_map1_guard_footstep");
                yield return footstepSoundHandle;
                if (footstepSoundHandle.Status == AsyncOperationStatus.Succeeded)
                {
                    footstepSound = footstepSoundHandle.Result;
                }
            }
            actionExecutor.PlaySound(footstepSound);
            yield return null;
        }
        void OnDestroy()
        {
            if(footstepSoundHandle.IsValid()) Addressables.Release(footstepSoundHandle);
            if(animatorHandle.IsValid()) Addressables.Release(animatorHandle);
        }
    }
}
