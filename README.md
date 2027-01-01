# WinTray Mic Picker

Windows 시스템 트레이에서 마이크 입력 장치를 빠르게 선택하는 작은 도구입니다.

## 사용 방법

1. 저장소의 **Releases**에서 `MicrophonePicker.exe`를 내려받아 원하는 폴더에 보관합니다.
2. 실행 후 트레이의 파란 마이크 아이콘을 클릭합니다. 보이지 않으면 숨겨진 아이콘(`^`)을 확인합니다.
3. 원하는 입력 장치를 선택합니다. Windows의 기본 입력과 통화용 입력에 함께 적용됩니다.

- 현재 기본 마이크에 체크 표시가 나타납니다.
- 기본 마이크와 통화용 마이크가 다르면 통화용 장치에 `[통화용]`이 표시됩니다.
- 아이콘 위에 마우스를 올리면 현재 기본 마이크를 확인할 수 있습니다.
- 우클릭 메뉴의 **로그인 시 자동 실행**을 선택하면 현재 사용자 계정으로 자동 실행됩니다. 기본값은 꺼짐입니다.
- **Windows 소리 설정**으로 이동하거나 **종료**할 수 있습니다.
- 실행만으로는 마이크 설정을 바꾸지 않습니다. 사용자가 장치를 선택할 때만 변경합니다.

자체적으로 입력 장치를 지정한 앱은 앱 내부 설정을 따를 수 있습니다. 장치 변경 후 앱에서 입력을 다시 시작해야 할 수도 있습니다.

## 실행 환경

- Windows 10/11 x64
- .NET Framework 4.x 및 Windows Forms
- 일반 실행에는 관리자 권한이 필요하지 않습니다.
- 외부 패키지나 네트워크 연결이 필요하지 않습니다.
- 마이크 소리를 녹음하거나 외부로 전송하지 않습니다.

## 소스에서 빌드

Windows PowerShell에서 저장소 폴더로 이동한 뒤 실행합니다.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Windows의 .NET Framework C# 컴파일러를 사용하며, 실행 파일은 `dist\MicrophonePicker.exe`에 생성됩니다.

장치 열거 및 기본 장치 조회를 확인하는 읽기 전용 진단 명령:

```powershell
Start-Process .\dist\MicrophonePicker.exe -ArgumentList '--diagnose microphone-diagnostic.txt' -Wait
Get-Content .\microphone-diagnostic.txt
```

진단 파일에는 PC의 오디오 장치 이름과 ID가 포함됩니다. 저장소에는 커밋하지 마세요.

## 동작 방식 및 제한

Windows Core Audio로 활성 입력 장치를 열거하고 Windows Forms의 `NotifyIcon`으로 메뉴를 제공합니다. 기본 장치 변경에는 Windows의 비공개 `IPolicyConfig` COM 인터페이스를 사용합니다. 향후 Windows 업데이트에서 동작이 달라질 수 있습니다.

변경에 실패하면 이전 역할별 입력 장치 복원을 시도합니다. 출력 장치, 마이크 접근 권한 및 시스템 음량은 변경하지 않습니다.

자동 실행을 해제하려면 메뉴의 **로그인 시 자동 실행** 체크를 끄세요. 이후 **종료**하고 프로그램 파일을 제거하면 됩니다.

## 파일

- `MicrophonePicker.cs`: 트레이 UI 및 오디오 장치 선택 기능
- `build.ps1`: 외부 패키지 없는 로컬 빌드
- 릴리스의 `MicrophonePicker.exe`: 바로 실행 가능한 프로그램
- 릴리스의 `SHA256SUMS.txt`: 실행 파일 무결성 확인용 해시
