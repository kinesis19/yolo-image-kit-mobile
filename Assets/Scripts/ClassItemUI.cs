using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class ClassItemUI : MonoBehaviour {
    public TextMeshProUGUI idText;
    public TMP_InputField classNameInput;
    public Button selectButton;

    // 현재 아이템의 클래스 ID와 UIManager의 선택 함수를 저장할 변수
    public int ClassId { get; private set; }
    private Action<int> onSelectCallback;

    void Start() {
        // 선택 버튼이 클릭되면 등록된 콜백 함수를 호출
        selectButton.onClick.AddListener(() => {
            onSelectCallback?.Invoke(ClassId);
        });
    }

    // UIManager가 이 함수를 호출하여 각 아이템을 설정함
    public void Setup(int id, string name, Action<int> onSelect) {
        this.ClassId = id;
        this.onSelectCallback = onSelect;

        idText.text = "ID: " + id;
        classNameInput.text = name;
    }

    // 선택 상태에 따라 버튼 텍스트를 변경하는 함수
    public void UpdateSelectionState(bool isSelected) {
        selectButton.GetComponentInChildren<TextMeshProUGUI>().text = isSelected ? "Selected" : "Select";
    }
}