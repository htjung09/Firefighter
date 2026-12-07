# Firefighter · 학교 화재 대응 실습

Meta Quest 3 혼합현실 훈련입니다. 실제 공간을 보면서 제자리에서 학교 화재 장면을 관찰하고, 단서를 찾아 소화용구를 선택합니다. Unity 6.3 (6000.3.6f1) 프로젝트입니다.

| 훈련 장면 | 판단할 단서 | 연습할 소화용구 |
| --- | --- | --- |
| 과학실 | 휴지통 속 종이가 타고 있음 | A 표시가 있는 ABC 분말소화기 |
| 컴퓨터실 | 멀티탭 표시등이 켜져 있고 전원이 연결됨 | C 표시가 있는 CO₂ 소화기. 이 훈련의 ABC 분말소화기에도 C 표시가 있음 |
| 축제 먹거리 부스 | 튀김 냄비의 조리유가 과열됨 | K 표시가 있는 습식 소화기 |
| 투척 훈련 | 작은 종이 화재와 용기의 A급 적응 표시 | 훈련용 A급 수계 투척용 소화용구 |

분말의 연쇄반응 억제, CO₂의 산소 농도 감소, K급 약제의 비누화와 냉각을 사용 중과 결과 화면에서 확인할 수 있습니다. 위험한 약제 선택, 약제 부족, 일부만 진화해 일어나는 재발화, 투척 실패를 판정하고 훈련 기록에 다시 볼 이유를 남깁니다. 훈련 타이머와 약제 게이지는 시뮬레이션 값입니다. 실제로는 제품의 적응 화재 라벨과 사용법을 확인하고, 불이 커지거나 연기가 많고 퇴로가 불확실하면 즉시 대피해 안전한 곳에서 119에 신고합니다.

## Unity에서 체험하기

Unity Hub에서 이 폴더를 열고, Project 창의 `Assets/Firefighter/Scenes/Training.unity`를 더블 클릭한 뒤 Play를 누릅니다. 데스크톱 체험에는 헤드셋과 Quest 패키지가 필요하지 않습니다.

| 동작 | Unity Game 뷰 | Meta Quest 3 Touch Plus |
| --- | --- | --- |
| 훈련, 단서, 용구 선택 | 왼쪽 클릭 | 오른손으로 가리키고 트리거 |
| 소화기 안전핀 뽑기 | P | 왼손을 노란 고리에 대고 왼쪽 그립을 누른 채 당기기 |
| 조준 및 분사 | 불꽃 아래에 마우스를 맞추고 왼쪽 버튼을 누른 채 좌우로 움직이기 | 오른손으로 불꽃 아래를 겨냥하고 트리거를 누른 채 좌우로 움직이기 |
| 투척용 용구 | 오른쪽 버튼을 누르고 조준한 뒤 놓기 | 오른쪽 그립을 누르고, 불 쪽으로 짧게 움직이며 놓기 |
| 대피 | Esc 또는 대피 버튼 | 오른손 B 버튼 또는 대피 버튼 |
| 시야 앞에 다시 배치 | 로비 버튼 또는 R | 로비 버튼 또는 오른손 A 버튼 |

패널과 불은 배치 지점에 고정됩니다. 주위에 여유가 있는 곳에서 컨트롤러 스트랩을 착용한 뒤 제자리에서 조작합니다. 결과 화면의 훈련 선택 버튼으로 돌아가거나 같은 시나리오를 다시 시작할 수 있습니다. 훈련 기록은 실행 중 유지됩니다.

## Quest 3용 APK 만들기

1. Unity Hub에서 이 프로젝트의 Editor 버전에 Android Build Support와 Android SDK & NDK Tools, OpenJDK를 추가합니다.
2. **Firefighter → Quest 3 → 1. Install XR Packages**로 Unity OpenXR: Meta와 AR Foundation을 설치합니다. 이미 패키지가 설치돼 있으면 다음 단계로 넘어갑니다.
3. **2. Configure Android**를 실행합니다. 이 메뉴는 **Input System Package (New)**를 설정하고 Android OpenXR과 Meta Quest Support, Touch Plus, Meta Quest: Session, Meta Quest: Camera (Passthrough)를 켭니다. Unity가 재시작을 요청하면 재시작한 뒤 빌드합니다. AR Camera Manager와 AR Session은 빌드 시 훈련 씬에 추가됩니다.
4. **File → Build Profiles → Meta Quest**를 활성화한 뒤 **Build**를 눌러 APK를 저장합니다. Firefighter 메뉴의 **3. Build Android APK**를 쓰면 `Builds/Firefighter-Quest3.apk`에 저장됩니다.
5. 개발자 모드와 USB 디버깅을 허용한 Quest 3에 Meta Quest Developer Hub로 APK를 설치합니다. 설치 후 패스스루, 양손 추적, 트리거·그립, 네 훈련의 성공과 재도전을 확인합니다.

## 참고 자료

- 프로젝트 자료 폴더의 발표 슬라이드, 화학적 분석, UIUX 설계와 화면 시안
- [한국청소년활동진흥원 화재별 소화기 사용법](https://m.kywa.or.kr/notice/notice_view.do?no=34218&page=notice)
- [화재안전기술기준 NFTC 101](https://www.law.go.kr/LSW/admRulInfoP.do?admRulSeq=2100000233388)
- [소방청 투척용소화용구 형식승인 기준](https://www.law.go.kr/admRulInfoP.do?admRulSeq=2100000226250)
- [인천소방본부 K급 소화기 안내](https://www.incheon.go.kr/119/NE030401/2065857)
- [Unity OpenXR Meta 패스스루 설정](https://docs.unity.cn/Packages/com.unity.xr.meta-openxr@2.4/manual/features/camera.html)
