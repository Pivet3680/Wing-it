# ADR-0004 — Tilemap Scene 뷰 좌표 변환 수정

- 날짜: 2026-11-24
- 상태: 확정
- 관련 시스템: Unity 6.3 LTS, 2D Tilemap Editor 1.0.0, 초원 타일 텍스처

## 배경

Unity 콘솔의 `Screen position out of view frustum` 호출 기록이 `GridEditorUtility.ScreenToLocal`의 직교 카메라 분기로 이어졌다. 이 분기는 깊이 0의 화면 좌표를 `ScreenToWorldPoint`로 변환했다. 같은 에디터 세션에서 초원 시트 한 장의 DX12 업로드 요청이 33,030,144바이트였고, 로그에 표시된 버퍼는 16,777,216바이트였다.

## 결정

이미 사용 중인 Tilemap Editor 1.0.0을 `Packages/com.unity.2d.tilemap`에 포함하고, 직교 Scene 뷰에서 `Camera.ScreenPointToRay`로 작업 평면에 투영한다. 기존 화면 좌표 변환과 원근 뷰 경로는 유지한다. 패키지 캐시의 수정은 다음 해석 시 사라질 수 있고, 이 방식은 동일한 버전의 수정 내역을 프로젝트에 보관한다.

초원 시트 4장의 Standalone 임포트에 BC7을 적용했다. 1792×4608 해상도와 스프라이트 분할, GUID, 원본 PNG를 유지한다. 예상 GPU 텍스처 크기는 한 장당 8,257,536바이트다.

## 영향 범위와 검증

- `packages-lock.json`은 같은 이름과 버전의 Tilemap Editor를 로컬 포함 패키지로 해석한다. 프로젝트의 다른 패키지 버전은 이번 결정의 대상에서 제외한다. 향후 Unity 업데이트 시 해당 좌표 변환의 공식 수정 여부를 확인한다.
- Unity 6000.3.28f1 실제 에디터에서 직교 Scene 뷰 세 좌표의 작업 평면 투영을 확인했다. 검증 중 프러스텀 오류는 0건이었다.
- Windows/DX12에서 BC7과 원래 해상도, 시트별 126개 스프라이트, GameScene 초원 타일 885칸을 확인했다. Play Mode로 진입해 초원과 캐릭터 표시를 확인했다. 해당 재임포트와 재생 중 같은 버퍼 오류는 다시 발생하지 않았다.

[Unity 화면 좌표 광선 API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Camera.ScreenPointToRay.html) · [Unity BC7 형식](https://docs.unity3d.com/kr/6000.0/ScriptReference/TextureFormat.html)

