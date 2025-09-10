[1mdiff --git a/Assets/Scripts/UIManager.cs b/Assets/Scripts/UIManager.cs[m
[1mindex c626282..7950477 100644[m
[1m--- a/Assets/Scripts/UIManager.cs[m
[1m+++ b/Assets/Scripts/UIManager.cs[m
[36m@@ -28,6 +28,8 @@[m [mpublic class UIManager : MonoBehaviour[m
     public Button previousImageButton;[m
     public Button nextImageButton;[m
     public Button deleteBoxButton;[m
[32m+[m[32m    public Button addClassButton;[m
[32m+[m[32m    public Button deleteClassButton;[m
     [m
     [Header("Drawing")][m
     public RectTransform drawingBoxVisual; // UI 준비 단계에서 만든 그리기용 UI[m
[36m@@ -57,11 +59,42 @@[m [mpublic class UIManager : MonoBehaviour[m
         nextImageButton.onClick.AddListener(OnClick_NextImage);[m
         deleteBoxButton.onClick.AddListener(OnClick_DeleteBox);[m
         [m
[32m+[m[41m        [m
[32m+[m[32m        addClassButton.onClick.AddListener(OnClick_AddClass);[m
[32m+[m[32m        deleteClassButton.onClick.AddListener(OnClick_DeleteClass);[m
[32m+[m[41m        [m
         UpdateNavigationButtons();[m
         GenerateClassListUI(initialClassNames);;[m
         deleteBoxButton.interactable = false;[m
     }[m
     [m
[32m+[m[32m    public void OnClick_AddClass()[m
[32m+[m[32m    {[m
[32m+[m[32m        // 현재 UI에 있는 클래스 이름들을 가져옴[m
[32m+[m[32m        List<string> currentClassNames = GetCurrentClassNamesFromUI();[m
[32m+[m[41m        [m
[32m+[m[32m        // 새 클래스를 목록에 추가함[m
[32m+[m[32m        currentClassNames.Add("New Class");[m
[32m+[m[41m        [m
[32m+[m[32m        // 변경된 목록으로 UI를 다시 생성함[m
[32m+[m[32m        GenerateClassListUI(currentClassNames);[m
[32m+[m[32m    }[m
[32m+[m
[32m+[m[32m    public void OnClick_DeleteClass() {[m
[32m+[m[32m        List<string> currentClassNames = GetCurrentClassNamesFromUI();[m
[32m+[m[32m        // 목록에 클래스가 하나만 남았을 경우 삭제하지 않음.[m
[32m+[m[32m        if (currentClassNames.Count <= 1) {[m
[32m+[m[32m            Debug.LogWarning("최소 1개의 클래스는 유지해야 합니다.");[m
[32m+[m[32m            return;[m
[32m+[m[32m        }[m
[32m+[m[41m        [m
[32m+[m[32m        // 마지막 클래스를 목록에서 제거함[m
[32m+[m[32m        currentClassNames.RemoveAt(currentClassNames.Count - 1);[m
[32m+[m[41m        [m
[32m+[m[32m        // 변경된 목록으로 UI를 다시 생성함[m
[32m+[m[32m        GenerateClassListUI(currentClassNames);[m
[32m+[m[32m    }[m
[32m+[m[41m    [m
     public void OnClick_DeleteBox() {[m
         if (currentlySelectedBox == null) return;[m
 [m
