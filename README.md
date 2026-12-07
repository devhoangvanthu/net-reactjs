# Face Finder

A small .NET 8 + React application for enrolling a profile photo and finding the same face in a group photo. Face detection and matching run locally with OpenCV YuNet and SFace; uploaded images are processed in memory and are not saved.

## Features

- `POST /api/users/recognize`: multipart fields `username` and `photo`; validates that a profile photo contains exactly one detectable face and returns the supplied username and face metadata.
- `POST /api/users/locate`: multipart fields `username`, `profilePhoto`, and `groupPhoto`; compares the profile face against faces detected in the group image, returning match coordinates and a PNG image with red rectangles around matches.
- React UI with profile/group image uploads, drag-and-drop, progress and validation states, responsive layout, and annotated results.

## Face model files

Download the ONNX models from the OpenCV Zoo model pages and put them under `server/FaceRecognition.Api/models/`:

- YuNet: `face_detection_yunet_2023mar.onnx` from <https://github.com/opencv/opencv_zoo/tree/main/models/face_detection_yunet>
- SFace: `face_recognition_sface_2021dec.onnx` from <https://github.com/opencv/opencv_zoo/tree/main/models/face_recognition_sface>

The model files are intentionally not committed. You can override their directory and filenames using `FaceModels:Directory`, `FaceModels:Detector`, and `FaceModels:Recognizer` configuration values.

## Run locally

Requires .NET 8, Node.js 20+, and the two model files above.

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

## API examples

```bash
curl -F 'username=Alex' -F 'photo=@profile.jpg' http://localhost:5000/api/users/recognize
curl -F 'username=Alex' -F 'profilePhoto=@profile.jpg' -F 'groupPhoto=@team.jpg' http://localhost:5000/api/users/locate
```

The locator uses SFace cosine similarity with a default threshold of `0.363`; tune this threshold against representative images for your deployment. False matches and missed matches are possible, especially with small, occluded, angled, or low-quality faces. This is a face-matching tool, not proof of identity. Obtain permission before processing people's face images and use it in accordance with applicable laws and policies.
