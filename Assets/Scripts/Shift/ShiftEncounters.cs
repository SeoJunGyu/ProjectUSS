using AfterRiver.Harvest;
using UnityEngine;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        // 장면 하나에서 발견한 물건을 먼저 보여 준다. 대화로 만난 넋의 긴 사연은 도감에 남긴다.
        private bool IsEncounter => isDailyStory && page == 0;
        private int clueItem;
        private string cluePlace;
        private int knock;

        private void Notice(string place, int item, string cue)
        {
            cluePlace = place;
            clueItem = item;
            tales[0] = cue;
            taleCount = 1;
        }

        private void Answer(int soul, string words)
        {
            storySouls[taleCount] = soul;
            tales[taleCount++] = words;
        }

        private void CollectTodaysTales()
        {
            taleCount = 0;
            switch (day)
            {
                case 1:
                    Notice("뱃전", 0, "똑, 똑.\n강림이 건넨 빈 호리병을 안에서 누가 두드린다.");
                    Answer(0, "아야! 그만 흔들어. 귀가 마개에 꼈단 말이야.\n내 방아공이를 따라 물에 뛰어들었는데…\n저기 갓 쓴 아저씨까지 같이 딸려 왔어!");
                    Answer(3, "덕분에 갓은 건졌소만, 편지가 다 젖었구려.\n잠깐, 이 글씨는 내 것이 아니오.\n「아들아, 밥 식는다.」 …누구 어머니가 쓴 게요?");
                    break;
                case 2:
                    Notice("나루터", 14, "어젯밤 갓선비가 두고 간 편지에 물이 번진다.\n종이 너머로 붉은 등 하나가 비친다.");
                    Answer(1, "그 등 좀 이리 비춰 주시겠어요?\n혼례 날 잃어버린 꽃신이 저기 보여요.\n어머, 신발 속에 누가 종이를 접어 넣었네.");
                    Answer(4, "제가 띄운 등이에요. 저 종이는 등 밑에 매단 이름표고요.\n이상하네요. 다른 등은 다 제 주인을 찾아갔는데…\n이 등만 벌써 몇백 번이나 나루로 돌아와요.");
                    break;
                case 3:
                    Notice("물가", 27, "등 밑에 달린 이름표가 바람에 뒤집힌다.\n뒷면에 별 하나와 작은 손자국이 찍혀 있다.");
                    Answer(2, "그거 내 손자국이야. 키가 안 닿아서 목말을 탔거든.\n날 태워 준 나루 아저씨가 여기 꼭 매 두랬어.\n산 아래서 어머니가 찾으러 오신다고.");
                    Answer(6, "그 산이 물에 잠긴 지도 오래됐지.\n그런데도 저녁이면 산 아래서 밥 짓는 냄새가 난다네.\n저 아이를 태운 사내는 아직도 여기 있나?");
                    break;
                case 4:
                    Notice("뱃전", 0, "병을 기울이자 별 모양의 불꽃이 쏟아진다.\n하나는 금빛인데, 다른 하나는 푸른빛이다.");
                    Answer(5, "왜, 별은 다 금빛일 줄 알았어?\n난 여기서 누굴 기다리다 보니 이렇게 파래졌지.\n저 여우한텐 들키지 마. 또 그 목소리를 흉내 낼라.");
                    Answer(7, "기다리면 청빛, 그리우면 홍빛, 놓지 못하면 금빛이 돼.\n근데 네 병 맨 밑에 가라앉은 그 목소리…\n그건 내가 흉내 낼 수가 없어. 부를 이름이 없거든.");
                    break;
                case 5:
                    Notice("물안개", 0, "병 속에서 군화 끄는 소리가 난다.\n청빛 안개 너머로 점호가 들린다. 대답은 한 명이 모자란다.");
                    Answer(8, "다시! …아니다. 그만 세어라.\n우리 막내가 물에 빠졌을 때 뛰어든 사공이 있었다.\n병사를 다 건지고 보니 그 사공이 없더구나.");
                    Answer(9, "그날 그 사공이 내게 청한 게 하나 있었지.\n제 어미가 물가에서 기다리니, 해 지기 전에 보내 달라고.\n허나 나루엔 사공이 한 명은 남아야 한다.");
                    break;
                case 6:
                    Notice("왕실의 거울", 20, "물에 뜬 거울을 닦는다.\n거울 속 강림의 목에도 낯익은 붉은 목도리가 감겨 있다.");
                    Answer(10, "내 거울엔 가장 그리운 날이 비친단다.\n저 사내도 한때는 너처럼 붉은 목도리를 맸지.\n어머니가 손수 짜 주셨다며 어찌나 자랑하던지.");
                    break;
                case 7:
                    Notice("꺼진 등", 14, "강림이 돌아간 자리에 꺼진 등이 놓여 있다.\n일곱 밤 동안 떠돌던 바로 그 등이다.");
                    Answer(11, state.longRun ?
                        "심지에 남은 불을 내게 다오. …이제 글씨가 보이느냐?\n「무」. 이름 두 글자 중 하나가 아직 물속에 있구나.\n그 사내가 마지막으로 노를 저은 곳을 찾아라." :
                        "불에 비춰 보아라. 등 아래 적힌 이름은 무진.\n강림이 이 나루에 묶이기 전의 이름이다.\n네가 그 자리를 받으면, 비로소 제 이름으로 건너겠지.");
                    break;
                case 8:
                    Notice("빈 나룻배", 0, "노를 거꾸로 세우자 어제 건넨 넋들의 빛이 되돌아온다.\n세 빛이 겹친 자리에서 낮은 웃음소리가 샌다.");
                    Answer(7, "이제 들려. 「무… 아, 밥 식는다.」\n어제까진 저 사람 입만 움직였거든.\n네 병에 남은 한 글자만 더 찾으면 나도 부를 수 있겠어.");
                    break;
                case 9:
                    Notice("명부 곁", 6, "마른 붓 끝에서 먹물이 떨어진다.\n서로 다른 네 사람의 필체로 같은 이름이 적힌다. 강림.");
                    Answer(3, "보시오. 이 획은 왼손잡이가 썼고, 이건 아이의 글씨요.\n나루를 맡은 이가 바뀔 때마다 필체는 달라지는데…\n어찌 서명은 죄다 강림이란 말이오?");
                    break;
                case 10:
                    Notice("잠긴 산길", 20, "같은 달이 비친 물에 거울을 댄다.\n한쪽엔 강림이, 다른 쪽엔 노를 든 사내가 선다.");
                    Answer(6, "그래, 저쪽이 내 산에서 나무를 해 가던 녀석이야.\n사공이 된 날 제 이름을 노에 새겨 왔지.\n닳아서 안 보일 테니 손끝으로 짚어 보게.");
                    break;
                case 11:
                    Notice("낡은 노", 14, "등을 가까이 대고 노의 손잡이를 더듬는다.\n손때 묻은 홈에 물이 차오른다. 「진」.");
                    Answer(4, "무진… 드디어 등 주인을 찾았네요.\n그런데 이 이름을 부르자마자 저승문이 열렸다가 닫혔어요.\n아직 이쪽에서 누군가 붙들고 있나 봐요.");
                    break;
                case 12:
                    Notice("저승문", 16, "호리병을 문 가까이 가져가자 빗장이 떨린다.\n빗장에는 강림의 관인과 똑같은 자국이 파여 있다.");
                    Answer(11, "저 자국에 네 인장을 겹쳐 보아라. 이제 두 칸만 남았구나.\n마지막 칸을 채우면 네 이름이 그 자리에 새겨진다.\n그리고 무진의 이름은 저쪽에서 부를 수 있게 되지.");
                    break;
                case 13:
                    Notice("점호대", 0, "똑, 똑. 첫날과 같은 소리다.\n이번엔 병 속에서 누군가 한 사람씩 이름을 부른다.");
                    Answer(8, "막내까지 다 대답했다. 이제 사공 하나만 남았다.\n…내가 그날 사공에게 건넨 마지막 말이 뭔지 아느냐?\n다음 배가 오면 보내 준다고 했다.");
                    break;
                case 14:
                    Notice("마지막 나루", 0, "산신령이 말한 밥 냄새가 난다.\n강 건너 집 한 채에 불이 들어오고, 병 속에서 숟가락이 달그락거린다.");
                    Answer(9, "오늘 네가 마지막으로 건넬 넋은 무진이다.\n인장이 다 찍히면 그 병을 강림 앞에 놓아라.\n저쪽에서 어미가 제 아들을 부를 수 있도록.");
                    break;
            }
        }

        private void ShowMemory()
        {
            chapter.text = $"{day}일차    /    나루에 든 넋";
            knock = 0;
            if (IsEncounter)
            {
                speaker.text = cluePlace;
                if (clueItem == 0)
                {
                    memory.texture = bottle;
                    memory.uvRect = new Rect(0, 0, 1, 1);
                }
                else ShowCharm(memory, data.charms[clueItem - 1]);
                memory.rectTransform.sizeDelta = new Vector2(144, 144);
                memoryLight.color = Gold;
                return;
            }
            int id = storySouls[page];
            speaker.text = data.spirits[id].name;
            memory.texture = atlas;
            memory.uvRect = Cell(id, 0);
            memory.rectTransform.sizeDelta = new Vector2(240, 240);
            memoryLight.color = MarkTint(state.HasLights ? Lights.Hue(id) : id);
            Play(drops[id % drops.Length], .18f);
        }

        private void AnimateEncounter(float rise, float sway)
        {
            float hit = 0;
            if (IsEncounter)
            {
                if (knock == 0 && lineTime >= .42f)
                {
                    Play(drops[0], .32f);
                    knock++;
                }
                if (knock == 1 && lineTime >= .82f)
                {
                    Play(drops[1], .24f);
                    knock++;
                }
                if (Motion && knock > 0)
                    hit = Mathf.Clamp01(1 - (lineTime - (knock == 1 ? .42f : .82f)) / .28f);
            }
            float x = IsEncounter ? 615 : 248;
            memory.rectTransform.anchoredPosition = memoryLight.rectTransform.anchoredPosition =
                At(x, 313 + sway * 3 + 46 * rise - 14 * hit);
            memory.rectTransform.localRotation = Quaternion.Euler(0, 0, hit * (knock == 1 ? -8 : 8));
        }
    }
}
