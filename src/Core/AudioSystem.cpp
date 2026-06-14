#include "Audio/AudioSystem.h"
#include <fstream>

#pragma comment(lib, "xaudio2.lib")

namespace Engine
{
    namespace
    {
        // 표준 RIFF/WAVE PCM 파일을 파싱해 포맷과 PCM 데이터를 채운다.
        // fmt 청크와 data 청크 외 다른 청크(LIST, fact 등)가 있어도 건너뛰며 탐색한다.
        bool ParseWavFile(const std::wstring& path, SoundData& outSound)
        {
            std::ifstream file(path, std::ios::binary);
            if (!file)
            {
                return false;
            }

            char riffHeader[4] = {};
            file.read(riffHeader, 4);
            if (riffHeader[0] != 'R' || riffHeader[1] != 'I' || riffHeader[2] != 'F' || riffHeader[3] != 'F')
            {
                return false;
            }

            unsigned int riffSize = 0;
            file.read(reinterpret_cast<char*>(&riffSize), sizeof(riffSize));

            char waveHeader[4] = {};
            file.read(waveHeader, 4);
            if (waveHeader[0] != 'W' || waveHeader[1] != 'A' || waveHeader[2] != 'V' || waveHeader[3] != 'E')
            {
                return false;
            }

            bool foundFmt  = false;
            bool foundData = false;

            while (file && (!foundFmt || !foundData))
            {
                char chunkId[4] = {};
                unsigned int chunkSize = 0;

                file.read(chunkId, 4);
                file.read(reinterpret_cast<char*>(&chunkSize), sizeof(chunkSize));
                if (!file)
                {
                    break;
                }

                if (chunkId[0] == 'f' && chunkId[1] == 'm' && chunkId[2] == 't' && chunkId[3] == ' ')
                {
                    WAVEFORMATEX format = {};
                    const unsigned int readSize = (std::min)(chunkSize, static_cast<unsigned int>(sizeof(WAVEFORMATEX)));
                    file.read(reinterpret_cast<char*>(&format), readSize);

                    // fmt 청크가 WAVEFORMATEX보다 작을 수 있으므로(표준 PCM 16바이트) 안전하게 보정
                    if (readSize < sizeof(WAVEFORMATEX))
                    {
                        format.cbSize = 0;
                    }

                    outSound.format = format;
                    foundFmt = true;

                    // 청크 크기가 읽은 양보다 크면 남은 바이트 스킵
                    if (chunkSize > readSize)
                    {
                        file.seekg(chunkSize - readSize, std::ios::cur);
                    }
                }
                else if (chunkId[0] == 'd' && chunkId[1] == 'a' && chunkId[2] == 't' && chunkId[3] == 'a')
                {
                    outSound.buffer.resize(chunkSize);
                    file.read(reinterpret_cast<char*>(outSound.buffer.data()), chunkSize);
                    foundData = true;
                }
                else
                {
                    // 알 수 없는 청크는 건너뛴다
                    file.seekg(chunkSize, std::ios::cur);
                }

                // 청크는 2바이트 정렬(패딩)됨
                if (chunkSize % 2 != 0)
                {
                    file.seekg(1, std::ios::cur);
                }
            }

            return foundFmt && foundData;
        }
    }

    bool AudioSystem::Initialize()
    {
        HRESULT hr = XAudio2Create(&xaudio, 0, XAUDIO2_DEFAULT_PROCESSOR);
        if (FAILED(hr))
        {
            return false;
        }

        hr = xaudio->CreateMasteringVoice(&masteringVoice);
        if (FAILED(hr))
        {
            return false;
        }

        return true;
    }

    bool AudioSystem::LoadSound(const std::string& name, const std::wstring& filePath)
    {
        SoundData sound;
        if (!ParseWavFile(filePath, sound))
        {
            return false;
        }

        sounds[name] = std::move(sound);
        return true;
    }

    void AudioSystem::Play(const std::string& name, bool loop)
    {
        auto found = sounds.find(name);
        if (found == sounds.end() || !xaudio)
        {
            return;
        }

        // 이미 재생 중인 동일 이름의 보이스가 있다면 정리 후 새로 생성
        Stop(name);

        const SoundData& sound = found->second;

        IXAudio2SourceVoice* sourceVoice = nullptr;
        HRESULT hr = xaudio->CreateSourceVoice(&sourceVoice, &sound.format);
        if (FAILED(hr))
        {
            return;
        }

        XAUDIO2_BUFFER buffer = {};
        buffer.AudioBytes = static_cast<UINT32>(sound.buffer.size());
        buffer.pAudioData = sound.buffer.data();
        buffer.Flags      = XAUDIO2_END_OF_STREAM;
        buffer.LoopCount  = loop ? XAUDIO2_LOOP_INFINITE : 0;

        hr = sourceVoice->SubmitSourceBuffer(&buffer);
        if (FAILED(hr))
        {
            sourceVoice->DestroyVoice();
            return;
        }

        sourceVoice->Start(0);

        activeVoices[name] = { sourceVoice };
    }

    void AudioSystem::Stop(const std::string& name)
    {
        auto found = activeVoices.find(name);
        if (found == activeVoices.end())
        {
            return;
        }

        if (found->second.voice)
        {
            found->second.voice->Stop(0);
            found->second.voice->DestroyVoice();
        }

        activeVoices.erase(found);
    }

    void AudioSystem::SetVolume(const std::string& name, float volume)
    {
        auto found = activeVoices.find(name);
        if (found == activeVoices.end() || !found->second.voice)
        {
            return;
        }

        found->second.voice->SetVolume(volume);
    }

    void AudioSystem::Shutdown()
    {
        for (auto& item : activeVoices)
        {
            if (item.second.voice)
            {
                item.second.voice->Stop(0);
                item.second.voice->DestroyVoice();
            }
        }
        activeVoices.clear();
        sounds.clear();

        if (masteringVoice)
        {
            masteringVoice->DestroyVoice();
            masteringVoice = nullptr;
        }

        if (xaudio)
        {
            xaudio->Release();
            xaudio = nullptr;
        }
    }
}
