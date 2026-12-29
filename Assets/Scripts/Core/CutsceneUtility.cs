using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Granny3OSP.UI;

namespace Granny3OSP.Core
{
    /// <summary>
    /// Shared utilities for in-game Escape and Game Over cutscenes (camera switching,
    /// player control teardown, enemy AI/NavMesh lock-free positioning, and legacy Animation playback).
    /// </summary>
    public static class CutsceneUtility
    {
        public static void DisablePlayerForCutscene(GameObject playerObj)
        {
            GameHUDController.Instance?.SetMainHudVisible(false);

            if (playerObj != null)
            {
                var fps = playerObj.GetComponent<MobileFPS>();
                if (fps != null)
                {
                    fps.AbleToMove = false;
                    fps.isAllowedToMove = false;
                    fps.CamK = false;
                    if (fps.playerCamera2 != null) fps.playerCamera2.enabled = false;
                }

                var look = playerObj.GetComponent<PlayerLook>();
                if (look != null) look.enabled = false;

                var move = playerObj.GetComponent<PlayerMovement>();
                if (move != null) move.enabled = false;

                foreach (var cam in playerObj.GetComponentsInChildren<Camera>(true))
                    cam.enabled = false;

                foreach (var al in playerObj.GetComponentsInChildren<AudioListener>(true))
                    al.enabled = false;
            }

            if (Camera.main != null && (playerObj == null || Camera.main.transform.IsChildOf(playerObj.transform)))
                Camera.main.enabled = false;
        }

        public static void ActivateCutsceneRoot(GameObject root, int cameraDepth = 10)
        {
            if (root == null) return;
            root.SetActive(true);

            var cams = root.GetComponentsInChildren<Camera>(false);
            foreach (var cam in cams)
            {
                if (cam == null) continue;
                cam.enabled = true;
                cam.depth = cameraDepth;
            }

            var anims = root.GetComponentsInChildren<Animation>(false);
            foreach (var anim in anims)
            {
                if (anim == null) continue;
                anim.cullingType = AnimationCullingType.AlwaysAnimate;
                if (anim.playAutomatically)
                    PlayAnimationClip(anim);
            }
        }

        public static void PlaceCutsceneCharacter(GameObject character, Transform target, string clipName = null, WrapMode? overrideWrapMode = WrapMode.Loop)
        {
            if (character == null || target == null) return;
            if (character.transform.parent != null && !character.transform.parent.gameObject.activeSelf)
                character.transform.parent.gameObject.SetActive(true);
            character.SetActive(true);

            var aiGranny = character.GetComponent<AI_Granny>();
            if (aiGranny != null) { aiGranny.StopAllCoroutines(); aiGranny.enabled = false; }

            var aiGrandpa = character.GetComponent<AI_Grandpa>();
            if (aiGrandpa != null) { aiGrandpa.StopAllCoroutines(); aiGrandpa.enabled = false; }

            var aiSlendrina = character.GetComponent<AI_Slendrina>();
            if (aiSlendrina != null) { aiSlendrina.StopAllCoroutines(); aiSlendrina.enabled = false; }

            var eyesGranny = character.GetComponentInChildren<Eyes_Granny>(true);
            if (eyesGranny != null) eyesGranny.enabled = false;

            var eyesGrandpa = character.GetComponentInChildren<Eyes_Grandpa>(true);
            if (eyesGrandpa != null) eyesGrandpa.enabled = false;

            var shootGranny = character.GetComponentInChildren<ShootLogicGranny>(true);
            if (shootGranny != null) shootGranny.enabled = false;

            var shootGrandpa = character.GetComponentInChildren<ShootLogic>(true);
            if (shootGrandpa != null) shootGrandpa.enabled = false;

            var agent = character.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;

            var rb = character.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            foreach (var r in character.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null) r.enabled = true;
            }

            foreach (var anim in character.GetComponentsInChildren<Animation>(true))
            {
                if (anim == null) continue;
                if (!anim.gameObject.activeSelf) anim.gameObject.SetActive(true);
                anim.Stop();
                anim.cullingType = AnimationCullingType.AlwaysAnimate;
            }

            character.transform.position = target.position;
            character.transform.rotation = target.rotation;

            if (!string.IsNullOrEmpty(clipName))
                PlayCharacterClip(character, clipName, overrideWrapMode);
        }

        public static bool PlayCharacterClip(GameObject character, string clipName, WrapMode? overrideWrapMode = null)
        {
            if (character == null || string.IsNullOrEmpty(clipName)) return false;
            foreach (var anim in character.GetComponentsInChildren<Animation>(true))
            {
                if (anim != null && anim.GetClip(clipName) != null)
                {
                    anim.cullingType = AnimationCullingType.AlwaysAnimate;
                    PlayAnimationClip(anim, clipName, overrideWrapMode);
                    return true;
                }
            }
            return false;
        }

        public static void PlayAnimationClip(Animation anim, string clipName = null, WrapMode? overrideWrapMode = null)
        {
            if (anim == null) return;
            anim.cullingType = AnimationCullingType.AlwaysAnimate;

            string targetName = clipName;
            if (string.IsNullOrEmpty(targetName) || anim.GetClip(targetName) == null)
            {
                if (anim.clip != null)
                    targetName = anim.clip.name;
                else
                {
                    foreach (AnimationState st in anim)
                    {
                        if (st != null && st.clip != null)
                        {
                            targetName = st.name;
                            break;
                        }
                    }
                }
            }

            if (string.IsNullOrEmpty(targetName)) return;
            AnimationClip targetClip = anim.GetClip(targetName);
            if (targetClip == null) return;

            anim.Stop();
            anim.clip = targetClip;
            AnimationState state = anim[targetName];
            if (state != null)
            {
                state.enabled = true;
                state.weight = 1f;
                state.speed = 1f;
                state.time = 0f;
                state.layer = 0;
                if (overrideWrapMode.HasValue)
                    state.wrapMode = overrideWrapMode.Value;
            }
            anim.Rewind(targetName);
            anim.Play(targetName, PlayMode.StopAll);
        }

        public static Coroutine FadeBlack(MonoBehaviour host, float fromAlpha, float toAlpha, float duration)
        {
            if (host == null) return null;
            return host.StartCoroutine(FadeBlackRoutine(fromAlpha, toAlpha, duration));
        }

        private static IEnumerator FadeBlackRoutine(float fromAlpha, float toAlpha, float duration)
        {
            float elapsed = 0f;
            float dur = Mathf.Max(0.01f, duration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / dur));
                GameHUDController.Instance?.SetBlackEndVisible(a > 0.005f, a);
                yield return null;
            }
            GameHUDController.Instance?.SetBlackEndVisible(toAlpha > 0.005f, toAlpha);
        }
    }
}
