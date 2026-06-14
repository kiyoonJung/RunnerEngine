#include "Core/Application.h"
#include "Input/Input.h"
#include "Scene/Scene.h"
#include <comdef.h>

namespace Engine
{
    Application* Application::instance = nullptr;

    static LRESULT CALLBACK AppWindowProc(HWND hwnd, UINT message, WPARAM wParam, LPARAM lParam)
    {
        if (message == WM_DESTROY)
        {
            PostQuitMessage(0);
            return 0;
        }

        if (message == WM_SIZE && Application::Instance())
        {
            const int width = LOWORD(lParam);
            const int height = HIWORD(lParam);
            if (width > 0 && height > 0)
            {
                Application::Instance()->OnResize(width, height);
            }
        }

        return DefWindowProc(hwnd, message, wParam, lParam);
    }

    bool Application::Initialize(HINSTANCE appInstance, std::unique_ptr<Scene> startScene)
    {
        instance = this;
        scene = std::move(startScene);

        // XAudio2(COM 기반) 사용을 위해 COM 초기화
        // 그래픽(D3D11)과는 독립적으로 동작하며, Shutdown 시 CoUninitialize와 짝을 맞춘다.
        const HRESULT comResult = CoInitializeEx(nullptr, COINIT_MULTITHREADED);
        const bool comInitialized = SUCCEEDED(comResult);

        if (!window.Initialize(appInstance, 1280, 720, L"Runner Engine - Basic DX11 Runner", AppWindowProc))
        {
            return false;
        }

        if (!graphics.Initialize(window.Handle(), window.Width(), window.Height()))
        {
            return false;
        }

        if (!audio.Initialize())
        {
            // 오디오 초기화에 실패해도 게임 자체는 계속 진행한다.
            // (사운드 없이도 플레이는 가능해야 하므로 false를 반환하지 않음)
        }

        scene->Initialize(graphics);
        time.Reset();

        comInitializedFlag = comInitialized;
        return true;
    }

    int Application::Run()
    {
        MSG message = {};
        while (isRunning)
        {
            if (PeekMessage(&message, nullptr, 0, 0, PM_REMOVE))
            {
                if (message.message == WM_QUIT)
                {
                    isRunning = false;
                }
                TranslateMessage(&message);
                DispatchMessage(&message);
            }
            else
            {
                Input::Update();
                if (Input::IsKeyDown(VK_ESCAPE))
                {
                    RequestQuit();
                }

                const float dt = time.Tick();
                scene->Update(dt);

                graphics.BeginFrame({ 0.08f, 0.10f, 0.14f, 1.0f });
                scene->Render(graphics);
                graphics.EndFrame();
            }
        }

        scene.reset();
        audio.Shutdown();
        graphics.Shutdown();
        window.Shutdown();

        if (comInitializedFlag)
        {
            CoUninitialize();
        }

        instance = nullptr;
        return 0;
    }

    void Application::OnResize(int width, int height)
    {
        window.SetSize(width, height);
        graphics.Resize(width, height);
    }
}