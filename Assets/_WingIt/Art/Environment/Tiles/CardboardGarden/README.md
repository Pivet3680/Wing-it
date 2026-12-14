# 골판지 정원

`Assets/Scenes/GrassCardboardGarden.unity`를 열고 Play를 누르면 플레이어와 펫으로 일곱 발판을 건너 오른쪽 깃발까지 갈 수 있다.

- `A` / `D`로 이동하고 `W`로 점프한다. `Space`로 기존 대시를 쓸 수 있다.
- 구덩이에 떨어지거나 `R`을 누르면 출발 지점으로 돌아간다.

## 지형 편집

1. Play Mode를 끄고 `Window > 2D > Tile Palette`를 연다.
2. 팔레트에서 `Grass Cardboard Palette`, Active Target에서 `Terrain`, 브러시 목록에서 `Grass Cardboard Brush`를 고른다.
3. 팔레트 위쪽의 지형 타일을 클릭하고 Scene 뷰에서 Paint 또는 Box Fill로 칠한다. Erase 또는 Box Erase로 지운다.

`Cardboard Terrain` Rule Tile이 인접한 칸을 보고 잔디 윗면, 골판지 몸통, 물결 밑단과 모서리를 고른다. 자동 장식은 `Generated Details`에 배치되며, 브러시로 지형을 칠하거나 지우면 다시 계산된다. 꽃은 양 끝을 비운 일정 길이 이상의 잔디 위에만 나타나고, 잎은 더 짧은 구간에도 나타날 수 있다.

꽃이나 잎을 직접 배치하려면 Active Target을 `Hand-Placed Details`로 바꾸고 Default Brush로 팔레트 아래쪽의 장식 타일을 칠한다. 두 장식 레이어에는 지형 충돌이 없다.

지형 텍스처는 `Assets/Ground/grass_cardboard.png`의 잔디와 골판지에서 가져왔다. 종이꽃·잎·깃발 스프라이트와 종이 언덕 배경은 ImageGen으로 제작했다.
