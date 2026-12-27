using System.Collections;
using DeathrunBelowZero.Handlers;
using HootLib;
using Nautilus.Options;
using UnityEngine;
using UnityEngine.UI;

namespace DeathrunBelowZero.Components.NitrogenUI
{
    /// <summary>
    /// Shows the current safe depth and warns the player when they are about to exceed it.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup), typeof(HorizontalLayoutGroup))]
    internal class SafeDepthHud : MonoBehaviour
    {
        private const float HudScale = 0.6f;

        private CanvasGroup _canvasGroup;
        private bool _pdaOpen;
        private FastAscent _fastAscent;
        private MovingBarTween _accelTween;

        /// <summary>
        /// Create the depth hud object from components belonging to the depth compass.
        /// </summary>
        /// <returns>The GameObject that will hold all the components and child objects.</returns>
        public static GameObject Create()
        {
            GameObject gameObject = new GameObject("SafeDepthHud", typeof(SafeDepthHud));
            gameObject.transform.SetParent(uGUI.main.hud.transform.Find("Content"), false);
            gameObject.SetActive(true);

            return gameObject;
        }

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            SetupLayout();
            SetPositionFromConfig();
            transform.localScale *= HudScale;

            GameEventHandler.OnHudUpdate += OnHudUpdate;
            GameEventHandler.OnPdaStateChanged += OnPdaStateChanged;
            DeathrunInit._Config.ModOptions.OnChanged += OnSettingChanged;

            StartCoroutine(CreateChildren());
            RefreshVisibility();
        }

        /// <summary>
        /// Initialise the layout of all hud components.
        /// </summary>
        private void SetupLayout()
        {
            var layout = GetComponent<HorizontalLayoutGroup>();
            // We don't want controlled size, just the neat horizontal alignment.
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
        }

        private IEnumerator CreateChildren()
        {
            // Create the depth meter from existing vanilla components.
            BendsDepthCompass.Create(transform);

            // Load the accelerometer from a bundle made in unity editor.
            var fileRequest = AssetBundle.LoadFromFileAsync(Hootils.GetAssetHandle("safedepthhud"));
            yield return fileRequest;
            AssetBundle bundle = fileRequest.assetBundle;

            var objRequest = bundle.LoadAssetAsync<GameObject>("Accelerometer");
            yield return objRequest;
            GameObject accelPrefab = (GameObject)objRequest.asset;
            GameObject accelInstance = Instantiate(accelPrefab, transform, false);
            _accelTween = accelInstance.GetComponentInChildren<MovingBarTween>(true);

            // We're done with the bundle, unload it to free some memory. Sync because Subnautica's unity version
            // does not support UnloadAsync.
            bundle.Unload(false);

            // The prefab loads asynchronously. Subscribe only after its references are ready.
            _fastAscent = Player.main.GetComponent<FastAscent>();
            if (_fastAscent && _accelTween && _accelTween.barParent && _accelTween.movingBar)
            {
                _fastAscent.OnAscentRateChanged += OnAscentRateChanged;
            }
            else
            {
                Destroy(accelInstance);
                DeathrunInit._Log.Warn("Ascent indicator unavailable. Keeping the safe depth display active.");
            }

            RefreshVisibility();
        }

        private void OnDestroy()
        {
            if (_fastAscent)
                _fastAscent.OnAscentRateChanged -= OnAscentRateChanged;
            GameEventHandler.OnHudUpdate -= OnHudUpdate;
            GameEventHandler.OnPdaStateChanged -= OnPdaStateChanged;
            DeathrunInit._Config.ModOptions.OnChanged -= OnSettingChanged;
        }

        /// <summary>
        /// Ensure the accelerometer receives data to act on.
        /// </summary>
        private void OnAscentRateChanged(float rate)
        {
            if (_accelTween)
                _accelTween.SetTarget(0f, (rate - FastAscent.ResetThreshold) / FastAscent.DamageThreshold);
        }

        /// <summary>
        /// When the hud updates its vanilla elements, ensure this component is altered to match.
        /// </summary>
        private void OnHudUpdate(uGUI_SceneHUD hud)
        {
            RefreshVisibility();
        }

        /// <summary>
        /// When the PDA is opened make sure the hud disappears just like the vanilla depth compass.
        /// </summary>
        private void OnPdaStateChanged(bool open)
        {
            _pdaOpen = open;
            RefreshVisibility();
        }

        /// <summary>
        /// Reposition the UI when the user changes the corresponding setting in the mod menu.
        /// </summary>
        private void OnSettingChanged(object _, OptionEventArgs args)
        {
            if (args.Id == DeathrunInit._Config.NitrogenUiPosX.GetId() || args.Id == DeathrunInit._Config.NitrogenUiPosY.GetId())
                SetPositionFromConfig();
            if (args.Id == DeathrunInit._Config.HideNitrogenUiInPda.GetId())
                RefreshVisibility();
        }

        private void SetPositionFromConfig()
        {
            DeathrunUtils.SetRelativeScreenPosition(transform, DeathrunInit._Config.NitrogenUiPosX.Value,
                DeathrunInit._Config.NitrogenUiPosY.Value);
        }

        private void RefreshVisibility()
        {
            // The native HUD becomes active after the intro or a skip. Gate the parent
            // so the asynchronously loaded indicator cannot appear ahead of the compass.
            bool hideForPda = _pdaOpen && DeathrunInit._Config.HideNitrogenUiInPda.Value;
            _canvasGroup.alpha = uGUI.main.hud.active && !uGUI.isIntro && !hideForPda ? 1f : 0f;
        }
    }
}
