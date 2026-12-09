# ASM2 — Unity Game Client

Unity client cho bài ASM2 (GAM106): kết nối tới Backend Game API để đăng nhập, quản lý nhân vật và nạp tiền.

Repository này chỉ chứa **Unity client**. Backend ở repository riêng `lap7_BE`, Frontend ở `lap8_FE`.

## Công nghệ

- Unity `6000.3.24f1` (theo `ProjectSettings/ProjectVersion.txt`)
- C#
- UnityWebRequest cho gọi HTTP API
- TextMeshPro cho UI

## Cấu trúc thư mục

```text
Assets/
  Editor/        Asm2SceneBuilder.cs — dựng scene UI từ menu
  Scenes/        Main.unity
  Scripts/       ApiClient, GameUI, Models
  Fonts/         Font dùng cho UI
  Settings/      URP / render settings
  TextMesh Pro/  Asset TextMesh Pro
Packages/        manifest.json, packages-lock.json
ProjectSettings/ Cấu hình project (bắt buộc có)
```

Ba thư mục `Assets/`, `Packages/`, `ProjectSettings/` là bắt buộc để mở project bằng Unity Hub.

## Yêu cầu môi trường

- Unity Hub đã cài
- Unity version khớp `ProjectSettings/ProjectVersion.txt`
- Backend `lap7_BE` đang chạy tại `http://localhost:5254`

## Cách mở project

1. Mở Unity Hub.
2. **Add** → chọn thư mục chứa `Assets/`, `Packages/`, `ProjectSettings/`.
3. Mở project bằng Unity version được yêu cầu.

## Cách chạy

1. Khởi động Backend `lap7_BE` trước.
2. Mở `Assets/Scenes/Main.unity`.
3. Bấm **Play**.
4. Đăng nhập bằng tài khoản có sẵn trên Backend, hoặc đăng ký tài khoản mới qua Backend.

## Cấu hình Backend

Địa chỉ API của client nằm trong `Assets/Scripts/ApiClient.cs`. Đảm bảo khớp với Backend đang chạy:

- Backend mặc định: `http://localhost:5254`
- CORS phía Backend chỉ cho phép origin `http://localhost:3000` (dành cho web). Client Unity không bị giới hạn CORS.

Nếu đổi cổng Backend, sửa URL trong `ApiClient.cs` rồi chạy lại.

## Lưu ý khi chạy trên máy khác

- Không commit thư mục `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/` — Unity tự sinh lại khi mở project.
- `Assembly-CSharp*.csproj` và `GameClient.slnx` do Unity sinh ra, giữ lại để mở trực tiếp bằng Visual Studio.
- Không chỉnh `ProjectSettings/` nếu không cần; file này quyết định version Unity và cài đặt render.
