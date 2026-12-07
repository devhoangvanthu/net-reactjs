# Face Finder

A .NET 8 MVC API and React application for validating a profile photo and locating that person in a group photo. Face detection and matching run locally with OpenCV YuNet and SFace. Uploaded images and profile records are kept only in the EF Core InMemory database while the API process is running; restarting the API clears the database.

## Server structure
--dadasdasdasdasds
```text
server/FaceRecognition.Api/
  Controllers/FaceRegconizationController.cs
  DTOs/FaceRegconizationDTO.cs
  Data/ApplicationDbContext.cs
  Models/UserProfile.cs
  Repositories/UserRepository.cs
  Services/IFaceRegconization.cs
  Services/FaceRegconization.cs
  Services/Engine.cs
```

`FaceRegconizationController` exposes the HTTP endpoints. `FaceRegconization` coordinates the application workflow and profile persistence. `Engine` performs YuNet detection and SFace matching and is registered as a singleton in `Program.cs`; calls into the native OpenCV objects are synchronized. `UserRepository` updates profiles through `ApplicationDbContext`, configured with the EF Core InMemory provider.

## API

- `POST /api/users/recognize`: multipart fields `username` and `photo`. Validates that exactly one face appears and creates or updates the user's profile in memory.
- `POST /api/users/locate`: multipart fields `username`, `profilePhoto`, and `groupPhoto`. Matches the profile face against the group image, updates the profile, and returns face bounding boxes and a PNG image with matches outlined in red.
- `GET /api/health`: health check.

Each uploaded photo is limited to 10 MB. Example requests:

```bash
curl -F 'username=Alex' -F 'photo=@profile.jpg' http://localhost:5000/api/users/recognize
curl -F 'username=Alex' -F 'profilePhoto=@profile.jpg' -F 'groupPhoto=@team.jpg' http://localhost:5000/api/users/locate
```

## Face model files

Download the ONNX models from the OpenCV Zoo model pages and put them under `server/FaceRecognition.Api/models/`:

- YuNet: `face_detection_yunet_2023mar.onnx` from <https://github.com/opencv/opencv_zoo/tree/main/models/face_detection_yunet>
- SFace: `face_recognition_sface_2021dec.onnx` from <https://github.com/opencv/opencv_zoo/tree/main/models/face_recognition_sface>

The model files are intentionally not committed. Override their location or filenames using `FaceModels:Directory`, `FaceModels:Detector`, and `FaceModels:Recognizer` configuration values.

## Run locally

Requires .NET 8, Node.js 20+, and both model files above.

```bash
cd server/FaceRecognition.Api
dotnet restore
dotnet run --urls http://localhost:5000
```

In another terminal:

```bash
cd client
npm install
npm run dev
```

Open <http://localhost:5173>. To use a different API origin, set `VITE_API_URL` before starting Vite. CORS allows `http://localhost:5173` by default.

The locator uses SFace cosine similarity with a default threshold of `0.363`; tune this threshold against representative images. False matches and missed matches are possible, especially with small, occluded, angled, or low-quality faces. This is a face-matching tool, not proof of identity. Obtain permission before processing people's face images and comply with applicable laws and policies.

## Screenshots
[Step 1](https://github.com/devhoangvanthu/net-reactjs/blob/main/server/FaceRecognition.Api/Images/Screenshots/step1_input_user_profileimage.png?raw=true)
<img src="https://github.com/devhoangvanthu/net-reactjs/blob/main/server/FaceRecognition.Api/Images/Screenshots/step1_input_user_profileimage.png?raw=true" width="800" alt="Step 1" />
---
[Step 2](https://github.com/devhoangvanthu/net-reactjs/blob/main/server/FaceRecognition.Api/Images/Screenshots/step2_input_photo_having_userimage.png?raw=true)
<img src="https://github.com/devhoangvanthu/net-reactjs/blob/main/server/FaceRecognition.Api/Images/Screenshots/step2_input_photo_having_userimage.png?raw=true" width="800" alt="Step 2" />
---
[Step 3 - Final result](https://github.com/devhoangvanthu/net-reactjs/blob/main/server/FaceRecognition.Api/Images/Screenshots/step3_final_userface_bounding.png?raw=true)
<img src="https://github.com/devhoangvanthu/net-reactjs/blob/main/server/FaceRecognition.Api/Images/Screenshots/step3_final_userface_bounding.png?raw=true" width="800" alt="Step 3 - Final result" />
---
