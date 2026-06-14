#pragma once

#include <xaudio2.h>
#include <string>
#include <unordered_map>
#include <vector>

namespace Engine
{
    // 로딩된 WAV PCM 데이터 + 포맷 정보
    struct SoundData
    {
        WAVEFORMATEX format = {};
        std::vector<BYTE> buffer;
    };

    class AudioSystem
    {
    public:
        bool Initialize();
        void Shutdown();

        // WAV 파일을 미리 로딩해 이름으로 등록
        bool LoadSound(const std::string& name, const std::wstring& filePath);

        // 등록된 사운드를 재생. loop = true 면 무한 반복
        void Play(const std::string& name, bool loop = false);

        // 재생 중인 사운드를 정지 (loop 사운드 종료용)
        void Stop(const std::string& name);

        // 0.0 ~ 1.0 볼륨 설정 (1.0 = 원본)
        void SetVolume(const std::string& name, float volume);

    private:
        struct ActiveVoice
        {
            IXAudio2SourceVoice* voice = nullptr;
        };

        IXAudio2*               xaudio        = nullptr;
        IXAudio2MasteringVoice* masteringVoice = nullptr;

        std::unordered_map<std::string, SoundData>    sounds;       // 로딩된 PCM 데이터
        std::unordered_map<std::string, ActiveVoice>  activeVoices; // 현재 재생 중인 보이스
    };
}
