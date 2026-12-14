# ADR 0009 — 초원 1-1의 타일 충돌과 종이 지형 그림 분리

- 날짜 2026-12-13
- 상태 확정

## 배경과 대안

기존 골판지 타일은 짧은 무늬가 반복됐다. 큰 그림 한 장은 수정·임포트 범위가 넓고, 그림마다 충돌체를 두면 평지에 경계가 생긴다.

## 선택과 영향 범위

Stage 1-1의 0.75유닛 격자와 TilemapCollider2D, CompositeCollider2D를 유지한다. TilemapRenderer만 끄고 자식에 128 PPU 그림을 배치한다. 섬별로 잔디와 종이 지층을 연속해서 그린 뒤 양쪽에 1픽셀씩 겹쳐 잘라 필터링 경계가 드러나지 않도록 한다. 풀과 덩굴은 충돌에 참여하지 않는다.

## 편집 방법

[meadow.py](../../Tools/FlutterMeadow/meadow.py)의 `ROUTE`에는 섬별 시작 열과 각 구간의 (너비, 바닥부터의 높이)를 칸 단위로 적는다. 타일만 직접 수정하면 그림과 어긋나며 다음 실행에서 해당 변경이 덮어써진다. 씬을 백업하고 저장한 뒤 프로젝트 루트에서 실행한다. Python에 Pillow와 NumPy가 필요하다.

```powershell
python Tools/FlutterMeadow/meadow.py
unity command script eval --file Tools/FlutterMeadow/Apply.cs
```

[적용 스크립트](../../Tools/FlutterMeadow/Apply.cs)는 현재 열린 Stage 1-1에서 같은 배치 데이터로 타일과 그림을 갱신한다. 깃발·수집물·안내 위치는 별도로 검토하고 씬을 저장한다.

## 검증 상태

Unity 6000.7.0f1 Play Mode에서 지형 윤곽 3개, 표면과 틈, 벽 위치를 확인했다. 키보드 입력으로 수집물 3개와 체력 3칸을 유지한 채 결과 씬에 진입했다. [회귀 시험](../TESTING.md#stage-1-1-장애물과-체크포인트)을 따른다.
