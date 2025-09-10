using UnityEngine;
using UnityEngine.UI;
using TMPro; 

public class UIManager : MonoBehaviour
{
     [Header("Image Display")]
    public RawImage imageDisplayArea;
    public TextMeshProUGUI fileNameText;
    public TextMeshProUGUI directoryPathText;

    [Header("Class List")]
    public GameObject classScrollViewContent; // 클래스 아이템이 추가될 영역
    public GameObject classItemPrefab;      // 클래스 아이템 프리팹

    [Header("Buttons")]
    public Button saveButton;
    public Button openDirectoryButton;
}
