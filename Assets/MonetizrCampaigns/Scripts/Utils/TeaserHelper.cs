using System.Collections;
using UnityEngine;

namespace Monetizr.SDK.Utils
{
    /// <summary>
    /// Put this on the game's main menu object: the SDK teaser shows while the menu is active.
    /// Works before the SDK is initialized, and when it could not start.
    /// </summary>
    public class TeaserHelper : MonoBehaviour
    {
        void OnEnable()
        {
            // The menu counts as open from the next frame. Screen managers often enable a menu as the scene loads and
            // disable it in the same frame, before they show their first screen: the teaser showed, hid and showed again,
            // with two impressions.
            StartCoroutine(ReportMenuShownNextFrame());
        }

        void OnDisable()
        {
            // Deactivating the object stops the coroutine, but disabling only this component does not.
            StopAllCoroutines();
            MonetizrManager.OnMainMenuHide();
        }

        private IEnumerator ReportMenuShownNextFrame()
        {
            yield return null;
            MonetizrManager.OnMainMenuShow();
        }
    }
}
