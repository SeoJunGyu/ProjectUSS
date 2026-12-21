using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    // 항해 중 Enter는 화면의 명령 맵에서만 소비한다.
    public sealed class VoyageButton : Button
    {
        public override void OnSubmit(BaseEventData eventData)
        {
            eventData.Use();
        }
    }
}
