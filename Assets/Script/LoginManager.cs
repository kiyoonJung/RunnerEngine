using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using Firebase.Firestore;
using Firebase.Extensions;
using Unity.Services.Analytics;
using Unity.Services.Core;
public class LoginManager : MonoBehaviour
{
    // Inspector에서 연결할 UI 컴포넌트
    public TMP_InputField nicknameInput;
    public TextMeshProUGUI statusText;
    private const int MIN_LENGTH = 2; // 닉네임 최소 길이
    private const int MAX_LENGTH = 9; // 닉네임 최대 길이

    private FirebaseFirestore db;

    void Start()
    {
        // FirebaseManager 싱글톤에서 Firestore 인스턴스 가져오기
        if (FirebaseManager.Instance != null)
        {
            db = FirebaseManager.Instance.db;
        }
        else
        {
            Debug.LogError("FirebaseManager 인스턴스를 찾을 수 없습니다. Firebase 초기화 확인이 필요합니다.");
            // 오류 상태 표시
            statusText.text = "오류: 서버 연결 문제";
            return;
        }

        // 초기 상태 메시지 설정
        statusText.text = "환영합니다!";
        //엔터키 설정
        nicknameInput.onSubmit.AddListener(OnNicknameSubmit);
    }

    // 로그인 버튼 클릭 시 호출될 메인 함수
    public void AttemptLogin()
    {
        // 입력된 닉네임 가져오기 및 공백 제거
        //string studentId = studentIdInput.text.Trim();
        // 입력된 닉네임 가져오기 및 공백 제거
        string nickname = nicknameInput.text.Trim();

        if (string.IsNullOrEmpty(nickname))
        {
            statusText.text = "닉네임을 입력해주세요!";
            return;
        }


        // 닉네임 길이 유효성 검사 (한글, 영어 모두 허용)
        if (nickname.Length < MIN_LENGTH || nickname.Length > MAX_LENGTH)
        {
            statusText.text = $"닉네임은 {MIN_LENGTH}자 이상 {MAX_LENGTH}자 이하로 설정해야 합니다.";
            return; 
        }

        // 학번을 유저 고유 ID로 사용하여 Firestore에 기록합니다.
        //RegisterUser(studentId);
        RegisterUser(nickname);
    }
    //엔터키 입력 감지
    private void OnNicknameSubmit(string text)
    {
        // Enter 키를 누른 후 바로 로그인 시도
        AttemptLogin();
    }

    private void RegisterUser(string nickname)
    {
        statusText.text = "사용자 정보를 서버에 기록 중...";

        // 1. Firebase Firestore에 사용자 정보 저장 (새 문서 생성 또는 덮어쓰기)
        // 닉네임을 문서 ID로 사용하여 고유성을 확보합니다.
        DocumentReference userDocRef = db.Collection("users").Document(nickname);

        Dictionary<string, object> userData = new Dictionary<string, object>
        {
            { "nickname", nickname },
            { "best_score", 0 }, // 초기 점수 0으로 설정
            { "last_login", FieldValue.ServerTimestamp } // 로그인/업데이트 시각 기록
        };

        // SetOptions.MergeAll을 사용하여 기존 문서가 있어도 덮어쓰지 않고 필드만 업데이트
        userDocRef.SetAsync(userData, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                // 실패
                statusText.text = "서버 기록 실패: " + task.Exception.Message;
                Debug.LogError("Firebase 사용자 기록 실패: " + task.Exception);
            }
            else
            {
                // 성공
                Debug.Log($"Firebase에 사용자 '{nickname}' 정보 기록 성공.");

                // 2. 닉네임을 PlayerPrefs에 저장하여 게임 전체에서 참조 가능하게 함
                PlayerPrefs.SetString("CurrentStudentId", nickname);
                PlayerPrefs.Save();

                // 최종 성공 및 씬 전환
                statusText.text = $"'{nickname}'님 환영합니다! 게임 시작 중...";
                SceneManager.LoadScene("Lobby Scene"); // Lobby Scene 씬으로 이동
            }
        });
    }

}