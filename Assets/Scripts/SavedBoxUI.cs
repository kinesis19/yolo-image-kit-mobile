using UnityEngine;
using UnityEngine.UI;
using System;

public class SavedBoxUI : MonoBehaviour {
    // UIManager와 통신하기 위한 참조함
    private UIManager uiManager;
    // 이 박스가 가지고 있는 데이터 항목
    public BoundingBoxData BoxData { get; private set; }

    private Button button;
    private Outline outline;

    void Awake() {
        button = GetComponent<Button>();
        outline = GetComponent<Outline>();
        button.onClick.AddListener(OnBoxClicked);
    }

    // UIManager가 이 박스를 생성할 때 호출하여 정보를 설정함
    public void Setup(BoundingBoxData data, UIManager manager) {
        this.BoxData = data;
        this.uiManager = manager;
    }

    // 박스가 클릭되었을 때 UIManager에게 알림
    private void OnBoxClicked() {
        uiManager.OnBoxSelected(this);
    }

    // 선택 상태에 따라 외곽선 색상을 변경함
    public void SetSelectionState(bool isSelected) {
        if (outline != null) {
            outline.effectColor = isSelected ? Color.red : Color.yellow; // 선택되면 빨간색, 아니면 노란색
        }
    }
}