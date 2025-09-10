using UnityEngine;
using UnityEngine.EventSystems;

public class DrawingHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
    // UIManager와 통신하기 위한 참조임
    public UIManager uiManager;

    // 터치(펜)를 처음 눌렀을 때 호출함
    public void OnPointerDown(PointerEventData eventData) {
        Debug.Log("OnPointerDown DETECTED! - 그리기 시작 신호 감지됨");
        uiManager.StartDrawing(eventData.position);
    }

    // 누른 상태로 드래그할 때 계속 호출함
    public void OnDrag(PointerEventData eventData) {
        Debug.Log("OnDrag DETECTED! - 드래그 신호 감지됨");
        uiManager.UpdateDrawing(eventData.position);
    }

    // 터치(펜)를 뗐을 때 호출함
    public void OnPointerUp(PointerEventData eventData) {
        Debug.Log("OnPointerUp DETECTED! - 그리기 종료 신호 감지됨");
        uiManager.FinishDrawing(eventData.position);
    }
}