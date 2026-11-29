using UnityEngine;

namespace Slidoo
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaHudAnchor : MonoBehaviour
    {
        [SerializeField] private Vector2 position = new Vector2(0,1);
        [SerializeField] private Vector2 pivot = new Vector2(0,1);
        [SerializeField] private Vector2 inset = new Vector2(24,-24);
        [SerializeField] private Vector2 referenceSize = new Vector2(307,92);
        [SerializeField,Range(.01f,1)] private float widthFraction = .28f;
        [SerializeField,Range(.01f,1)] private float heightFraction = .07f;
        [SerializeField] private bool applyLayout = true;
        private void OnEnable() => Refresh();
        private void LateUpdate() => Refresh();
        public void Refresh()
        {
            if(!applyLayout)return;
            var rect=(RectTransform)transform;var parent=rect.parent as RectTransform;
            var canvas=GetComponentInParent<Canvas>();
            if(parent==null || canvas==null || referenceSize.x<=0 || referenceSize.y<=0)return;
            var camera=canvas.rootCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.rootCanvas.worldCamera;
            var bounds=parent.rect;
            Vector2 min=bounds.min,max=bounds.max;
            // Simulator Screen.safeArea is reliable during Play; outside Play its pixel size
            // can describe the previous device. Use the current canvas bounds for authoring.
            if(Application.isPlaying)
            {
                var safe=Screen.safeArea;
                if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,safe.min,camera,out min)
                    || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,safe.max,camera,out max))return;
                min=Vector2.Max(min,bounds.min);max=Vector2.Min(max,bounds.max);
            }
            var available=max-min;if(available.x<=0 || available.y<=0)return;
            float scale=Mathf.Min(available.x*widthFraction/referenceSize.x,available.y*heightFraction/referenceSize.y);
            var size=referenceSize*scale;
            var location=min+Vector2.Scale(available,position)+inset;
            // Keep the entire control inside the safe area, including its chosen pivot.
            location.x=Mathf.Clamp(location.x,min.x+size.x*pivot.x,max.x-size.x*(1-pivot.x));
            location.y=Mathf.Clamp(location.y,min.y+size.y*pivot.y,max.y-size.y*(1-pivot.y));
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=pivot;
            rect.sizeDelta=size;rect.localScale=Vector3.one;rect.anchoredPosition=location-bounds.center;
        }
    }
}
