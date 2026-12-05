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
            MonetizrManager.OnMainMenuShow();
        }

        void OnDisable()
        {
            MonetizrManager.OnMainMenuHide();
        }
    }
}
