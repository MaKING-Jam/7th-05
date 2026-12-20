# AI Disclosure

> 제7회 MaKING Jam 5팀 **세스코 지망생** · 게임 **불청객에게 박수를!**
>
> 최종 제출(2026.12.20) 기준입니다.

## 생성형 AI 사용 내역

| 사용 분야 | 사용한 AI 도구 | 활용 내용 |
| --- | --- | --- |
| 기획 | ChatGPT | 아이디어 구체화, 몬스터·아이템·웨이브 수치 정리 |
| 프로그래밍 | GitHub Copilot, Codex, ChatGPT, Claude | 코드 작성 보조, 오류 분석, 코드 리뷰와 머지, 빌드 |
| 사운드 | Claude | 효과음 코드 합성, 무료 효과음(Kenney CC0, Mixkit) 선별과 연결 |
| 그래픽 | ChatGPT | 캐릭터, 배경, 로고 이미지 생성 |
| 문서 | Claude | README·AI 공개 문서 작성 보조 |

## 제작 과정과 팀원 기여

AI는 보조 도구로만 사용했습니다. 게임 콘셉트와 규칙, 최종 수치는 팀이 정했고, AI가 만든 코드·이미지·소리는 팀원이 직접 검토하고 수정·테스트한 뒤 게임에 반영했습니다.

| 이름 | 역할 | 담당 업무 |
| --- | --- | --- |
| 황혜원 | PM, 기획, 그래픽, 사운드 | 프로젝트 총괄, 게임 기획, 그래픽 및 사운드 제작 |
| 김유나 | 리드 프로그래머, 사운드 | Unity·Git 환경 구성, GameManager, 웨이브 시스템, 강화 아이템, 효과음 |
| 조혜민 | 서브 프로그래머 | 몬스터, UI, 리더보드, 사운드 매니저 |
| 김지선 | 서브 프로그래머, 그래픽 | 2인 입력, 손 이동, 박수 판정, 스프라이트, 애니메이션, 이펙트 |

## 외부 리소스

| 리소스 이름 | 제작자 | 출처 | 라이선스 | 사용 위치 |
| --- | --- | --- | --- | --- |
| Cartoon FX Remaster Free | Jean Moreno | [Unity Asset Store](https://assetstore.unity.com/packages/vfx/particles/cartoon-fx-remaster-free-109565) | Unity Asset Store EULA (Extension Asset, 사용자별 1개 라이선스) | 박수 이펙트 |
| 카페24 써라운드 | 카페24 | [fonts.cafe24.com](https://fonts.cafe24.com/) | SIL Open Font License | 게임 내 전체 텍스트 |
| 小さな大脱走 | 松浦洋介 | [OpenTracks](https://opentracks.com/bgm/detail/14676) | OpenTracks Audio Usage License | 메인 화면 BGM |
| バタバタ逃走劇 | こばっと | [OpenTracks](https://opentracks.com/bgm/detail/23672) | OpenTracks Audio Usage License | 인게임 BGM |
| Impact Sounds | Kenney | [kenney.nl](https://kenney.nl) | CC0 | 효과음 (벌레 처치, 바퀴벌레 도주, 콤보 끊김) |
| Mixkit 무료 효과음 | Mixkit | [mixkit.co](https://mixkit.co) | Mixkit Sound Effects Free License | 효과음 (버튼, 콤보, 웨이브 시작·클리어, 아이템 선택, 게임 오버 등) |

효과음은 길이와 음량만 다듬어 사용했습니다(`Assets/Resources/Sfx/Pick`).

- Kenney: `cockroach_flee`, `combo_break`, `kill`, `kill_v2`, `kill_v3`
- Mixkit: `button`, `caffeine`, `clap_fail`, `clap_fail_v2`, `combo_up`, `restart`, `dash`, `game_over`, `giant_clap`, `laser`, `upgrade_pick`, `wave_clear`, `wave_start`
  - 원본: 1491 Arrow whoosh, 2141 Punch through air, 1109 Select click, 866 Fairy arcade sparkle, 216 Arcade game jump coin, 212 Retro game notification, 269 Quick win video game notification, 472 Slow sad trombone fail, 2155 Impact of a strong punch, 1681 Laser weapon shot, 1490 Fast whoosh transition, 2350 Magic sparkle whoosh

그 밖의 효과음(박수, 몬스터, 폭탄, 보스 등)은 Claude로 코드를 짜서 직접 합성했습니다.
