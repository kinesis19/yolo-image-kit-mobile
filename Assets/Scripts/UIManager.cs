using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SimpleFileBrowser;
using System.Collections.Generic;
using System.Linq;
using System.IO;

public struct BoundingBoxData {
    public Rect rect;
    public int classId;
}

public class UIManager : MonoBehaviour
{
    [Header("Image Display")]
    public RawImage imageDisplayArea;
    public TextMeshProUGUI fileNameText;
    public TextMeshProUGUI directoryPathText;

    [Header("Class List")]
    public GameObject classScrollViewContent;
    public GameObject classItemPrefab;

    [Header("Buttons")]
    public Button saveButton;
    public Button openDirectoryButton;
    public Button previousImageButton;
    public Button nextImageButton;
    public Button deleteBoxButton;
    public Button addClassButton;
    public Button deleteClassButton;
    
    [Header("Drawing")]
    public RectTransform drawingBoxVisual; // UI 준비 단계에서 만든 그리기용 UI
    public GameObject savedBoxPrefab; // UI 준비 단계에서 만든 저장된 box prefabs
    public RectTransform boxParent; // 저장된 박스들이 생성될 부모 (yolo_target_img의 RectTransform)
    
    private List<BoundingBoxData> currentImageLabels = new List<BoundingBoxData>(); // 현재 이미지의 라벨 데이터
    private Vector2 startDragPosition; // 드래그 시작 위치 (로컬 좌표)
    private bool isDrawing = false; // 현재 드래그 중인지 여부
    
    // 현재 열린 폴더의 이미지 파일 경로 리스트
    private List<string> imagePathsInFolder;
    
    // 현재 보고 있는 이미지의 인덱스
    private int currentImageIndex = -1; 
    
    private List<string> initialClassNames = new List<string> { "KUBO", "KULS", "Eclipse"  }; // 기본 클래스 목록
    private int currentSelectedClassId = -1; // 현재 선택된 클래스 ID
    
    // 박스 삭제 기능을 위한 변수
    private SavedBoxUI currentlySelectedBox;
    
    
    void Start() {
        openDirectoryButton.onClick.AddListener(OnClick_OpenDirectory);
        previousImageButton.onClick.AddListener(OnClick_PreviousImage);
        nextImageButton.onClick.AddListener(OnClick_NextImage);
        deleteBoxButton.onClick.AddListener(OnClick_DeleteBox);
        
        
        addClassButton.onClick.AddListener(OnClick_AddClass);
        deleteClassButton.onClick.AddListener(OnClick_DeleteClass);
        
        UpdateNavigationButtons();
        GenerateClassListUI(initialClassNames);;
        deleteBoxButton.interactable = false;
        
#if UNITY_ANDROID
        RequestStoragePermission();
#endif
    }
    
#if UNITY_ANDROID
    private void RequestStoragePermission() {
        // CheckPermission()은 bool 값을 반환합니다. true이면 권한이 이미 있는 것임
        if (SimpleFileBrowser.FileBrowser.CheckPermission()) {
            Debug.Log("저장소 권한이 이미 부여되어 있습니다.");
            return;
        }

        // 권한이 없다면(false) 비동기적으로 요청함
        SimpleFileBrowser.FileBrowser.RequestPermissionAsync((permission) => {
            // 요청 결과는 Permission enum 값으로 돌아오는 것임
            if (permission == SimpleFileBrowser.FileBrowser.Permission.Granted) {
                Debug.Log("저장소 권한이 성공적으로 부여되었습니다.");
            } else {
                Debug.LogWarning("저장소 권한 부여가 거부되었습니다.");
            }
        });
    }
#endif
    
    public void OnClick_AddClass()
    {
        // 현재 UI에 있는 클래스 이름들을 가져옴
        List<string> currentClassNames = GetCurrentClassNamesFromUI();
        
        // 새 클래스를 목록에 추가함
        currentClassNames.Add("New Class");
        
        // 변경된 목록으로 UI를 다시 생성함
        GenerateClassListUI(currentClassNames);
    }

    public void OnClick_DeleteClass() {
        List<string> currentClassNames = GetCurrentClassNamesFromUI();
        // 목록에 클래스가 하나만 남았을 경우 삭제하지 않음.
        if (currentClassNames.Count <= 1) {
            Debug.LogWarning("최소 1개의 클래스는 유지해야 합니다.");
            return;
        }
        
        // 마지막 클래스를 목록에서 제거함
        currentClassNames.RemoveAt(currentClassNames.Count - 1);
        
        // 변경된 목록으로 UI를 다시 생성함
        GenerateClassListUI(currentClassNames);
    }
    
    public void OnClick_DeleteBox() {
        if (currentlySelectedBox == null) return;

        currentImageLabels.Remove(currentlySelectedBox.BoxData);
        Destroy(currentlySelectedBox.gameObject);
        currentlySelectedBox = null;
        deleteBoxButton.interactable = false; // 삭제 후 비활성화함
        Debug.Log("박스가 삭제되었습니다.");
    }
   
    
    void GenerateClassListUI(List<string> classNames) {
        foreach (Transform child in classScrollViewContent.transform) {
            Destroy(child.gameObject);
        }

        for (int i = 0; i < classNames.Count; i++) {
            GameObject newItem = Instantiate(classItemPrefab, classScrollViewContent.transform);
            ClassItemUI itemUI = newItem.GetComponent<ClassItemUI>();
            
            if (itemUI != null) {
                itemUI.Setup(i, classNames[i], OnClassSelected);
            }
        }
        
        OnClassSelected(-1);
    }
    
    public void OnBoxSelected(SavedBoxUI selectedBox) {
        // 이전에 선택된 박스가 있었다면, 선택 해제 상태로 변경함
        if (currentlySelectedBox != null) {
            currentlySelectedBox.SetSelectionState(false);
        }

        // 새로 선택된 박스를 저장하고, 선택 상태로 변경함
        currentlySelectedBox = selectedBox;
        currentlySelectedBox.SetSelectionState(true);
        
        deleteBoxButton.interactable = true;
        Debug.Log("박스 선택됨: ClassID=" + selectedBox.BoxData.classId);
    }
    
    // 현재 UI의 InputField들로부터 최신 클래스 이름 목록을 가져옴
    private List<string> GetCurrentClassNamesFromUI() {
        List<string> currentNames = new List<string>();
        foreach (Transform child in classScrollViewContent.transform) {
            TMP_InputField inputField = child.GetComponent<ClassItemUI>()?.classNameInput;
            if (inputField != null) {
                currentNames.Add(inputField.text);
            }
        }
        return currentNames;
    }
    
    void OnClassSelected(int classId) {
        currentSelectedClassId = classId;
        Debug.Log("Selected Class ID: " + currentSelectedClassId);

        // 모든 클래스 아이템의 버튼 상태를 업데이트하여 시각적 피드백 제공함
        foreach (Transform child in classScrollViewContent.transform) {
            ClassItemUI itemUI = child.GetComponent<ClassItemUI>();
            if (itemUI != null)
            {
                // 자신의 ID와 현재 선택된 ID가 같은지 확인하여 상태 변경함
                itemUI.UpdateSelectionState(itemUI.ClassId == classId);
            }
        }
    }
    
    public void OnClick_OpenDirectory() {
        // 파일 브라우저를 '폴더 선택' 모드로 여는 기능
        FileBrowser.ShowLoadDialog(
            onSuccess: (paths) => { OnFolderSelected(paths[0]); }, // 성공 시의 콜백 함수
            onCancel: () => { Debug.Log("폴더 선택이 취소되었습니다."); },   // 취소 시의 콜백 함수
            pickMode: FileBrowser.PickMode.Folders, // 파일이 아닌 폴더를 선택하도록 설정
            allowMultiSelection: false,
            initialPath: null,
            title: "Select Image Folder",
            loadButtonText: "Select"
        );
    }
    
    
    public void OnClick_PreviousImage() {
        if (imagePathsInFolder == null || imagePathsInFolder.Count == 0) return;

        currentImageIndex--;
        // ⏪ 인덱스가 0보다 작아지면 마지막 이미지로 순환함
        if (currentImageIndex < 0) {
            currentImageIndex = imagePathsInFolder.Count - 1;
        }

        LoadImageAtIndex(currentImageIndex);
    }

    public void OnClick_NextImage() {
        if (imagePathsInFolder == null || imagePathsInFolder.Count == 0) return;

        currentImageIndex++;
        // ⏩ 인덱스가 리스트 범위를 벗어나면 첫 이미지로 순환함
        if (currentImageIndex >= imagePathsInFolder.Count) {
            currentImageIndex = 0;
        }

        LoadImageAtIndex(currentImageIndex);
    }
    
    // 파일 브라우저에서 폴더가 성공적으로 선택되었을 때 실행되는 함수
    private void OnFolderSelected(string folderPath) {
        Debug.Log("선택된 폴더: " + folderPath);
        directoryPathText.text = folderPath;

        // classes.txt 로딩 로직
        string classesFilePath = Path.Combine(folderPath, "classes.txt");
        List<string> classNamesFromFile = new List<string>();
        
        if (FileBrowserHelpers.FileExists(classesFilePath)) {
            string content = FileBrowserHelpers.ReadTextFromFile(classesFilePath);
            classNamesFromFile.AddRange(content.Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries));
            Debug.Log($"{classNamesFromFile.Count}개의 클래스를 classes.txt에서 불러왔습니다.");
            GenerateClassListUI(classNamesFromFile);
        } else {
            // 파일이 없으면 기본 클래스 목록으로 UI 생성함
            GenerateClassListUI(initialClassNames);
        }
        
        imagePathsInFolder = new List<string>();
        var entries = FileBrowserHelpers.GetEntriesInDirectory(folderPath, false);
        var imageExtensions = new List<string> { ".jpg", ".jpeg", ".png" };
        
        foreach (var entry in entries) {
            if (!entry.IsDirectory) {
                string extension = FileBrowserHelpers.GetFilename(entry.Path).ToLower();
                if (imageExtensions.Any(ext => extension.EndsWith(ext))) {
                    imagePathsInFolder.Add(entry.Path);
                }
            }
        }
        
        if (imagePathsInFolder.Count > 0) {
            currentImageIndex = 0;
            LoadImageAtIndex(currentImageIndex);
        } else {
            Debug.LogWarning("해당 폴더에 이미지 파일이 없습니다.");
            currentImageIndex = -1;
            imageDisplayArea.texture = null;
            fileNameText.text = "No images found in the selected folder.";
        }
        
        UpdateNavigationButtons();
        
    }

    // 지정된 인덱스의 이미지를 화면에 로드하는 함수
    private void LoadImageAtIndex(int index) {

        ClearAllBoxes();
        
        // early-return으로 바로 끝냄
        if (index < 0 || index >= imagePathsInFolder.Count) return;

        string imagePath = imagePathsInFolder[index];

        // FileBrowserHelpers를 사용해 파일을 byte 배열로 읽어옴 (Android 10+ 호환)
        byte[] imageData = FileBrowserHelpers.ReadBytesFromFile(imagePath);
        
        if (imageData == null || imageData.Length == 0) {
            Debug.LogError("이미지 데이터를 읽어올 수 없습니다: " + imagePath);
            return;
        }

        // Texture2D 객체를 생성하고 이미지 데이터를 로드함
        Texture2D texture = new Texture2D(2, 2);
        texture.LoadImage(imageData); // 이미지 크기에 맞게 텍스처 크기를 자동으로 조절함

        // RawImage 컴포넌트의 texture에 생성된 텍스처를 할당함
        imageDisplayArea.texture = texture;

        // UI에 파일 이름 표시함
        fileNameText.text = FileBrowserHelpers.GetFilename(imagePath);
        
        LoadLabelsForImage(imagePath);
    }
    
    private void UpdateNavigationButtons() {
        // 이미지 파일이 1개 이하일 경우 버튼을 비활성화, 2개 이상일 때만 활성화함
        bool enableButtons = (imagePathsInFolder != null && imagePathsInFolder.Count > 1);
        previousImageButton.interactable = enableButtons;
        nextImageButton.interactable = enableButtons;
    }
    
    
    // 그리기 시작 (DrawingHandler가 호출)
    public void StartDrawing(Vector2 screenPosition) {
        if (currentSelectedClassId < 0) {
            Debug.LogWarning("라벨링할 클래스를 먼저 선택합니다.");
            return;
        }

        isDrawing = true;
        drawingBoxVisual.gameObject.SetActive(true);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(boxParent, screenPosition, null, out startDragPosition);
        
        drawingBoxVisual.localPosition = startDragPosition;
        drawingBoxVisual.sizeDelta = Vector2.zero;
    }

    // 그리는 중 (DrawingHandler가 호출)
    public void UpdateDrawing(Vector2 screenPosition) {
        if (!isDrawing) return;

        Vector2 currentLocalPosition;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(boxParent, screenPosition, null, out currentLocalPosition);
        
        Vector2 halfSize = (currentLocalPosition - startDragPosition) * 0.5f;
        Vector2 center = startDragPosition + halfSize;
        
        drawingBoxVisual.localPosition = center;
        drawingBoxVisual.sizeDelta = new Vector2(Mathf.Abs(halfSize.x * 2), Mathf.Abs(halfSize.y * 2));
    }

    // 그리기 완료 (DrawingHandler가 호출)
    public void FinishDrawing(Vector2 screenPosition) {
        if (!isDrawing) return;

        isDrawing = false;
        drawingBoxVisual.gameObject.SetActive(false);

        Rect finalRect = new Rect(drawingBoxVisual.localPosition, drawingBoxVisual.sizeDelta);
        if (finalRect.width < 10 || finalRect.height < 10) return;

        BoundingBoxData newBox = new BoundingBoxData {
            rect = finalRect,
            classId = currentSelectedClassId
        };
        currentImageLabels.Add(newBox);
        
        Debug.Log($"박스 저장됨: ClassID={newBox.classId}, Rect={newBox.rect}");
        
        ShowSavedBox(newBox);
    }

    // 저장된 박스 UI를 화면에 생성함
    private void ShowSavedBox(BoundingBoxData boxData)
    {
        GameObject boxObject = Instantiate(savedBoxPrefab, boxParent);
        
        // SavedBoxUI 스크립트 설정
        SavedBoxUI boxUI = boxObject.GetComponent<SavedBoxUI>();
        boxUI.Setup(boxData, this);
        boxUI.SetSelectionState(false); // 초기 상태는 선택 안됨
        
        RectTransform rectTransform = boxObject.GetComponent<RectTransform>();
        rectTransform.localPosition = boxData.rect.position;
        rectTransform.sizeDelta = boxData.rect.size;
        TextMeshProUGUI classNameText = boxObject.GetComponentInChildren<TextMeshProUGUI>();
        
        if (classNameText != null) {
            List<string> currentClassNames = GetCurrentClassNamesFromUI();
            if (boxData.classId < currentClassNames.Count) {
                classNameText.text = currentClassNames[boxData.classId];
            }
        }
    }
    
    private void ClearAllBoxes() {
        // 데이터 clear
        currentImageLabels.Clear();
        currentlySelectedBox = null;
        deleteBoxButton.interactable = false;   

        // 화면에 그려진 박스 UI 오브젝트들 삭제하기
        // boxParent (yolo_target_img)의 자식들을 순회하며 삭제함
        foreach (Transform child in boxParent) {
            // DrawingBoxVisual은 삭제하면 안되므로 이름으로 구분함
            if (child.name != "DrawingBoxVisual") {
                Destroy(child.gameObject);
            }
        }
    }
    
    // public void OnClick_Save() {
    //     if (currentImageIndex < 0 || string.IsNullOrEmpty(directoryPathText.text)) return;
    //     
    //     // classes.txt 파일 저장(labelimg와의 호환을 위함)
    //     List<string> currentClassNames = GetCurrentClassNamesFromUI();
    //     string classesFilePath = Path.Combine(directoryPathText.text, "classes.txt");
    //     string classesFileContent = string.Join("\n", currentClassNames);
    //     FileBrowserHelpers.WriteTextToFile(classesFilePath, classesFileContent);
    //     Debug.Log($"classes.txt 저장/업데이트 완료: {classesFilePath}");
    //
    //     // 바운딩 박스 저장
    //     string imagePath = imagePathsInFolder[currentImageIndex];
    //     string outputPath = Path.ChangeExtension(imagePath, ".txt");
    //     List<string> yoloLines = new List<string>();
    //     float imageWidth = imageDisplayArea.texture.width;
    //     float imageHeight = imageDisplayArea.texture.height;
    //
    //     foreach (var boxData in currentImageLabels) {
    //         float xCenter = (boxData.rect.x + imageWidth / 2) / imageWidth;
    //         float yCenter = (-boxData.rect.y + imageHeight / 2) / imageHeight;
    //         float width = boxData.rect.width / imageWidth;
    //         float height = boxData.rect.height / imageHeight;
    //
    //         yoloLines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, 
    //             "{0} {1:F6} {2:F6} {3:F6} {4:F6}", 
    //             boxData.classId, xCenter, yCenter, width, height));
    //     }
    //
    //     string fileContent = string.Join("\n", yoloLines);
    //     FileBrowserHelpers.WriteTextToFile(outputPath, fileContent);
    //     Debug.Log($"라벨 저장 완료: {outputPath}");
    // }
    
    // UIManager.cs의 OnClick_Save 함수를 아래 내용으로 완전히 교체하세요.

    public void OnClick_Save(){
        if (currentImageIndex < 0 || string.IsNullOrEmpty(directoryPathText.text)) return;

        string currentDirectory = directoryPathText.text;

        List<string> currentClassNames = GetCurrentClassNamesFromUI();
        string classesFilePath = Path.Combine(currentDirectory, "classes.txt");
        if (FileBrowserHelpers.FileExists(classesFilePath)) {
            FileBrowserHelpers.DeleteFile(classesFilePath);
        }
        
        string createdClassesPath = FileBrowserHelpers.CreateFileInDirectory(currentDirectory, "classes.txt");
        if (createdClassesPath != null) {
            string classesFileContent = string.Join("\n", currentClassNames);
            FileBrowserHelpers.WriteTextToFile(createdClassesPath, classesFileContent);
            Debug.Log($"classes.txt 저장/업데이트 완료: {createdClassesPath}");
        } else {
            Debug.LogError("classes.txt 파일을 생성할 수 없습니다.");
        }

        string imagePath = imagePathsInFolder[currentImageIndex];
        
        string imageFileName = FileBrowserHelpers.GetFilename(imagePath);
        string yoloFileName = Path.GetFileNameWithoutExtension(imageFileName) + ".txt";

        string outputPath = Path.Combine(currentDirectory, yoloFileName);
        
        if (FileBrowserHelpers.FileExists(outputPath)) {
            FileBrowserHelpers.DeleteFile(outputPath);
        }
        
        string createdOutputPath = FileBrowserHelpers.CreateFileInDirectory(currentDirectory, yoloFileName);
        if (createdOutputPath != null) {
            List<string> yoloLines = new List<string>();
            float imageWidth = imageDisplayArea.texture.width;
            float imageHeight = imageDisplayArea.texture.height;

            foreach (var boxData in currentImageLabels) {
                float xCenter = (boxData.rect.x + imageWidth / 2) / imageWidth;
                float yCenter = (-boxData.rect.y + imageHeight / 2) / imageHeight;
                float width = boxData.rect.width / imageWidth;
                float height = boxData.rect.height / imageHeight;

                yoloLines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0} {1:F6} {2:F6} {3:F6} {4:F6}",
                    boxData.classId, xCenter, yCenter, width, height));
            }

            string fileContent = string.Join("\n", yoloLines);
            FileBrowserHelpers.WriteTextToFile(createdOutputPath, fileContent);
            Debug.Log($"라벨 저장 완료: {createdOutputPath}");
        } else {
            Debug.LogError($"{yoloFileName} 파일을 생성할 수 없습니다.");
        }
    }
    
    private void LoadLabelsForImage(string imagePath) {
        string labelPath = System.IO.Path.ChangeExtension(imagePath, ".txt");

        // 라벨 파일이 존재하지 않으면 아무것도 하지 않음
        if (!FileBrowserHelpers.FileExists(labelPath)) {
            return;
        }

        string fileContent = FileBrowserHelpers.ReadTextFromFile(labelPath);
        string[] lines = fileContent.Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries);

        float imageWidth = imageDisplayArea.texture.width;
        float imageHeight = imageDisplayArea.texture.height;

        foreach (var line in lines) {
            string[] parts = line.Split(' ');
            if (parts.Length < 5) continue;

            // YOLO 포맷을 BoundingBoxData로 역변환함
            int classId = int.Parse(parts[0]);
            float xCenter = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
            float yCenter = float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
            float width = float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);
            float height = float.Parse(parts[4], System.Globalization.CultureInfo.InvariantCulture);
        
            float rectWidth = width * imageWidth;
            float rectHeight = height * imageHeight;
            float rectCenterX = (xCenter * imageWidth) - (imageWidth / 2);
            float rectCenterY = -(yCenter * imageHeight) + (imageHeight / 2);
        
            BoundingBoxData loadedBox = new BoundingBoxData {
                rect = new Rect(new Vector2(rectCenterX, rectCenterY), new Vector2(rectWidth, rectHeight)),
                classId = classId
            };
        
            currentImageLabels.Add(loadedBox);
            ShowSavedBox(loadedBox);
        }
        
        Debug.Log($"{lines.Length}개의 라벨을 불러왔습니다: {labelPath}");
    }


}