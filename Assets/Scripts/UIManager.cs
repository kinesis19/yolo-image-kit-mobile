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
    void Start() {
        openDirectoryButton.onClick.AddListener(OnClick_OpenDirectory);
        previousImageButton.onClick.AddListener(OnClick_PreviousImage);
        nextImageButton.onClick.AddListener(OnClick_NextImage);
        UpdateNavigationButtons();
        GenerateClassListUI();
    }
    
    void GenerateClassListUI() {
        // 기존에 생성된 아이템이 있다면 모두 삭제함
        foreach (Transform child in classScrollViewContent.transform) {
            Destroy(child.gameObject);
        }

        // 클래스 이름 목록을 기반으로 UI 아이템 생성함
        for (int i = 0; i < initialClassNames.Count; i++) {
            GameObject newItem = Instantiate(classItemPrefab, classScrollViewContent.transform);
            ClassItemUI itemUI = newItem.GetComponent<ClassItemUI>();
            if (itemUI != null) {
                // 초기값 전달함
                itemUI.Setup(i, initialClassNames[i], OnClassSelected);
            }
        }
        
        // 초기 선택 상태 업데이트 (아무것도 선택되지 않은 상태이이임)
        OnClassSelected(-1);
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
        directoryPathText.text = folderPath; // UI에 폴더 경로 표시

        // 기존 이미지 리스트를 초기화
        imagePathsInFolder = new List<string>();

        // 호환성을 위해 FileBrowserHelpers를 사용하여 폴더 내 파일/폴더 목록을 가져옴
        
        var entries = FileBrowserHelpers.GetEntriesInDirectory(folderPath, false);

        // 이미지 확장자 목록 정의
        var imageExtensions = new List<string> { ".jpg", ".jpeg", ".png" };

        foreach (var entry in entries) {
            // 디렉토리가 아니고, 이미지 확장자를 포함하는 파일만 리스트에 추가함
            if (!entry.IsDirectory) {
                string extension = FileBrowserHelpers.GetFilename(entry.Path).ToLower();
                if (imageExtensions.Any(ext => extension.EndsWith(ext))) {
                    imagePathsInFolder.Add(entry.Path);
                }
            }
        }

        // 폴더에 이미지가 있는지 확인함
        if (imagePathsInFolder.Count > 0) {
            // 첫 번째 이미지를 로드함
            currentImageIndex = 0;
            LoadImageAtIndex(currentImageIndex);
        } else {
            Debug.LogWarning("해당 폴더에 이미지 파일이 없습니다.");
            imageDisplayArea.texture = null; // 이미지 표시 영역 초기화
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
    private void ShowSavedBox(BoundingBoxData boxData) {
        GameObject boxObject = Instantiate(savedBoxPrefab, boxParent);
        RectTransform rectTransform = boxObject.GetComponent<RectTransform>();
        
        rectTransform.localPosition = boxData.rect.position;
        rectTransform.sizeDelta = boxData.rect.size;

        TextMeshProUGUI classNameText = boxObject.GetComponentInChildren<TextMeshProUGUI>();
        if (classNameText != null) {
            // 하드코딩된 리스트 대신, 현재 UI에서 직접 클래스 이름을 가져와 표시함
            List<string> currentClassNames = GetCurrentClassNamesFromUI();
            if (boxData.classId < currentClassNames.Count) {
                classNameText.text = currentClassNames[boxData.classId];
            }
        }
    }
    
    private void ClearAllBoxes() {
        // 데이터 clear
        currentImageLabels.Clear();

        // 화면에 그려진 박스 UI 오브젝트들 삭제하기
        // boxParent (yolo_target_img)의 자식들을 순회하며 삭제함
        foreach (Transform child in boxParent) {
            // DrawingBoxVisual은 삭제하면 안되므로 이름으로 구분함
            if (child.name != "DrawingBoxVisual") {
                Destroy(child.gameObject);
            }
        }
    }
    
    public void OnClick_Save() {
        if (currentImageIndex < 0 || string.IsNullOrEmpty(directoryPathText.text)) return;
        
        // classes.txt 파일 저장(labelimg와의 호환을 위함)
        List<string> currentClassNames = GetCurrentClassNamesFromUI();
        string classesFilePath = Path.Combine(directoryPathText.text, "classes.txt");
        string classesFileContent = string.Join("\n", currentClassNames);
        FileBrowserHelpers.WriteTextToFile(classesFilePath, classesFileContent);
        Debug.Log($"classes.txt 저장/업데이트 완료: {classesFilePath}");

        // 바운딩 박스 저장
        string imagePath = imagePathsInFolder[currentImageIndex];
        string outputPath = Path.ChangeExtension(imagePath, ".txt");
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
        FileBrowserHelpers.WriteTextToFile(outputPath, fileContent);
        Debug.Log($"라벨 저장 완료: {outputPath}");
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