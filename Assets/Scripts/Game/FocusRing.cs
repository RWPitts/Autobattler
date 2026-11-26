using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Shows the focus ring only while the player moves through the UI with keyboard or gamepad: navigating puts
    /// .focus-visible on the panel's root and a pointer press takes it off, so a mouse click never leaves a ring.
    /// </summary>
    public sealed class FocusRing : MonoBehaviour
    {
        private const string FOCUS_VISIBLE_CLASS = "focus-visible";

        [SerializeField, Tooltip("A UI document of this scene. The ring covers its whole panel, which every document of the scene shares.")]
        private UIDocument document;

        private VisualElement panelRoot;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            if (root.panel != null)
            {
                Register(root.panel);
            }
            else
            {
                root.RegisterCallback<AttachToPanelEvent>(HandleAttached);
            }
        }

        private void OnDisable()
        {
            if (document != null && document.rootVisualElement != null)
            {
                document.rootVisualElement.UnregisterCallback<AttachToPanelEvent>(HandleAttached);
            }

            if (panelRoot == null)
            {
                return;
            }

            panelRoot.UnregisterCallback<NavigationMoveEvent>(ShowRing, TrickleDown.TrickleDown);
            panelRoot.UnregisterCallback<NavigationSubmitEvent>(ShowRing, TrickleDown.TrickleDown);
            panelRoot.UnregisterCallback<PointerDownEvent>(HideRing, TrickleDown.TrickleDown);
            panelRoot = null;
        }

        private void HandleAttached(AttachToPanelEvent evt)
        {
            document.rootVisualElement.UnregisterCallback<AttachToPanelEvent>(HandleAttached);
            Register(evt.destinationPanel);
        }

        private void Register(IPanel panel)
        {
            panelRoot = panel.visualTree;
            panelRoot.RegisterCallback<NavigationMoveEvent>(ShowRing, TrickleDown.TrickleDown);
            panelRoot.RegisterCallback<NavigationSubmitEvent>(ShowRing, TrickleDown.TrickleDown);
            panelRoot.RegisterCallback<PointerDownEvent>(HideRing, TrickleDown.TrickleDown);
        }

        private void ShowRing(EventBase _)
        {
            panelRoot.AddToClassList(FOCUS_VISIBLE_CLASS);
        }

        private void HideRing(PointerDownEvent _)
        {
            panelRoot.RemoveFromClassList(FOCUS_VISIBLE_CLASS);
        }
    }
}
