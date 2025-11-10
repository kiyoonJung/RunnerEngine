using UnityEngine;
using System.Collections;

public class CameraShake : MonoBehaviour
{
    private Vector3 originalPos;

    // 게임 시작 시 카메라의 원래 위치를 저장
    void Start()
    {
        originalPos = transform.localPosition;
    }

    // LifeManager가 이 함수를 호출할 것입니다.
    public void StartShake(float duration, float magnitude)
    {
        StartCoroutine(Shake(duration, magnitude));
    }

    // 지정된 시간(duration)과 강도(magnitude)만큼 카메라를 흔드는 코루틴
    private IEnumerator Shake(float duration, float magnitude)
    {
        float elapsed = 0.0f;

        while (elapsed < duration)
        {
            // 랜덤한 X, Y 오프셋 생성
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            // 카메라 위치를 (원래 위치 + 랜덤 오프셋)으로 변경
            transform.localPosition = new Vector3(originalPos.x + x, originalPos.y + y, originalPos.z);

            elapsed += Time.deltaTime;
            yield return null; // 다음 프레임까지 대기
        }

        transform.localPosition = originalPos; // 카메라 위치 원상 복구
    }
}