using UnityEngine;

namespace Autobattler
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ArenaBackdropFraming : MonoBehaviour
    {
        private Camera battleCamera;
        private Vector3 authoredScale;
        private float authoredWidth;

        private void Awake()
        {
            battleCamera = Camera.main;
            authoredScale = transform.localScale;
            authoredWidth = GetComponent<SpriteRenderer>().bounds.size.x;
        }

        private void LateUpdate()
        {
            if (battleCamera == null || !battleCamera.orthographic || authoredWidth <= 0f)
            {
                return;
            }

            float cameraWidth = 2f * battleCamera.orthographicSize * battleCamera.aspect;
            Vector3 scale = authoredScale;
            scale.x *= Mathf.Max(1f, cameraWidth / authoredWidth);
            transform.localScale = scale;
        }
    }
}
