using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        // 명령의 첫 문장은 수석 차사의 모습으로 끝까지 말한 뒤 직책을 넘겨받는다.
        private const float ChangeStart = 25.1f;
        private const float ChangeEnd = 28.2f;
        private const float EndOfOrder = 35.6f;
        private const float NamePause = 10f;
        private float orderTime;
        private Image freedFerryman;
        private RawImage releasedName;
        private Text nameOnWater;
        private static readonly string[] lastLines =
        {
            "일곱 인장이 다 찍혔구나.",
            "강림은 이 나루에 묶인 자의 이름이다.",
            "네가 그 자리를 이었으니…\n이제 저 병에 갇힌 내 이름도 풀리겠구나.",
            "무진아. 어서 들어와라. 밥 식는다.",
            "……예, 어머니.",
            OpeningCommand
        };

        private CanvasGroup succession, farewell, lastSpeech, titleRoll, newWrit;
        private RectTransform successor, desk, newBoat, oldMask, robeMask, nameBefore, nameAfter;
        private RawImage gateFire, wake, departing, inherited, heirloom, lantern, beam, rollPage;
        private Image heir, recruit, passenger, darkness;
        private Text lastWords, firstDay, formerTitle;
        private GameObject replayOrder;
        private readonly Image[] paidSeals = new Image[7], sealEdges = new Image[7];
        private RectTransform historyPage, freshPage;
        private float deskOffset;
        private readonly RawImage[] reflections = new RawImage[12];
        private RectTransform rollTop, rollBottom;
        private float sceneTime;
        private int speechIndex, glyphCount;
        private bool speaking, playingOrder;

        private CanvasGroup CreateSceneGroup(Transform parent, string id)
        {
            return Place(parent, id, 640, 360, 1280, 720).gameObject.AddComponent<CanvasGroup>();
        }

        // 두 장의 초상화를 같은 기준점에 두고 가려지는 영역만 움직인다.
        private RectTransform CreateCurtain(Transform parent, string id, int softness)
        {
            var window = Place(parent, id, 0, 0, 1, 1);
            window.pivot = new Vector2(0, 1);
            window.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(softness, 0);
            return window;
        }

        private static void SweepCurtains(RectTransform oldView, RectTransform newView, float width, float height, float t)
        {
            float edge = Mathf.Round(t * width);
            oldView.gameObject.SetActive(t < 1);
            newView.gameObject.SetActive(t > 0);
            oldView.anchoredPosition = At(edge, 0);
            oldView.sizeDelta = new Vector2(width - edge, height);
            newView.sizeDelta = new Vector2(edge, height);
            oldView.GetChild(0).GetComponent<RectTransform>().anchoredPosition = At(width / 2 - edge, height / 2);
        }

        private void BuildSuccession()
        {
            succession = CreateSceneGroup(verdict.transform, "FirstCommand");
            var stage = succession.transform;
            gateFire = Art(stage, halo, 677, 372, 460, 514);
            for (int i = 0; i < reflections.Length; i++)
                reflections[i] = Art(stage, halo, 640, 460, 100, 6);
            newBoat = Place(stage, "LastFerry", 640, 420, 320, 132);
            wake = Art(newBoat, circle, 160, 112, 320, 28);
            passenger = Box(newBoat, "Apprentice", 194, 50, 64, 80, Color.white);
            Art(newBoat, boat.texture, 160, 72, 320, 120);
            lantern = Art(newBoat, halo, 138, 54, 192, 146);

            farewell = CreateSceneGroup(stage, "Farewell");
            departing = Art(farewell.transform, magistrate, 242, 324, 360, 396);
            freedFerryman = Box(farewell.transform, "Mujin", 242, 324, 288, 360, Color.clear);
            releasedName = Art(stage, halo, 300, 406, 260, 145);
            nameOnWater = Label(stage, "ReturnedName", "무   진", 640, 295, 354, 32, paper, 72);
            recruit = Box(stage, "NewReaper", 1044, 350, 240, 300, Color.white);

            successor = Place(stage, "Successor", 1044, 323, 384, 410);
            oldMask = CreateCurtain(successor, "RedScarf", 22);
            heir = Box(oldMask, "Chief", 192, 205, 288, 360, Color.white);
            robeMask = CreateCurtain(successor, "Robes", 22);
            inherited = Art(robeMask, magistrate, 192, 205, 360, 396);
            beam = Art(successor, halo, 0, 205, 124, 508);

            BuildLastDesk(stage);
            BuildLastScroll(stage);
            heirloom = Art(stage, bottle, 640, 419, 80, 80);
            BuildLastSpeech(stage);
            darkness = Box(stage, "Nightfall", 640, 360, 1280, 720, Color.clear);
            firstDay = Label(stage, "FirstDayAgain", "첫날. 서른여섯 닢.", 640, 360, 970, 30, paper, 80);
            ButtonAt(stage, "SkipEnding", "연출 건너뛰기", 1142, 42, 200, SkipEnding);
        }

        private void BuildLastDesk(Transform parent)
        {
            desk = Place(parent, "LastDesk", 640, 492, 1280, 100);
            Box(desk, "Wood", 640, 50, 1280, 100, new Color32(37, 17, 25, 255));
            Box(desk, "Rim", 640, 5, 1280, 10, new Color32(148, 66, 37, 255));
            Box(desk, "Gold", 640, 4, 1280, 2, Gold);
            Box(desk, "Lacquer", 640, 17, 1280, 7, new Color32(79, 30, 31, 255));
            historyPage = Place(desk, "LastPage", 316, 17, 648, 108);
            historyPage.pivot = new Vector2(0, .5f);
            Art(historyPage, silk, 324, 54, 648, 108);
            freshPage = Place(desk, "FreshPage", 964, 17, 648, 108);
            freshPage.pivot = new Vector2(1, .5f);
            Art(freshPage, silk, 324, 54, 648, 108);
            Color ink = new Color32(70, 31, 26, 255);
            Color cinnabar = new Color32(155, 26, 19, 255);
            Label(freshPage, "Register", "수 습 차 사   명 부", 324, 54, 394, 26, ink, 60);
            for (int i = 0; i < 3; i++)
            {
                Box(freshPage, "Line", 113, 46 + i * 8, 90, 2, cinnabar);
                Box(freshPage, "Line", 535, 46 + i * 8, 90, 2, cinnabar);
            }
            for (int i = 0; i < paidSeals.Length; i++)
            {
                var stamp = Box(historyPage, "PaidDay" + i, 87 + 79 * i, 54, 58, 58, Danger);
                sealEdges[i] = stamp;
                stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? -6 : 4);
                Box(stamp.transform, "Edge", 29, 29, 50, 50, paper);
                paidSeals[i] = Box(stamp.transform, "Cinnabar", 29, 29, 45, 45, Danger);
                Label(stamp.transform, "Day", (i + 1).ToString(), 29, 29, 42, 24, paper);
            }
        }

        private void BuildLastScroll(Transform parent)
        {
            titleRoll = Place(parent, "FinalEdict", 640, 220, 880, 520).gameObject.AddComponent<CanvasGroup>();
            var roll = titleRoll.transform;
            roll.localScale = Vector3.one * .72f;
            rollPage = Art(roll, silk, 440, 16, 808, 488);
            rollPage.rectTransform.pivot = new Vector2(.5f, 1);
            newWrit = Place(roll, "Writ", 440, 260, 880, 520).gameObject.AddComponent<CanvasGroup>();
            var ink = newWrit.transform;
            Color red = new Color32(139, 32, 19, 255);
            Label(ink, "Court", "저   승   명   부", 440, 111, 640, 27, red, 52);
            Box(ink, "Rule", 440, 160, 586, 4, red);
            Label(ink, "Appointment", "수 석 차 사", 440, 244, 680, 70, new Color32(47, 23, 25, 255), 120);
            Label(ink, "Duty", "후임이 들었으니 전임의 이름을 돌려주라", 440, 362, 780, 34, red, 62);
            rollTop = BuildRod(roll);
            rollBottom = BuildRod(roll);
        }

        private void BuildLastSpeech(Transform parent)
        {
            lastSpeech = CreateSceneGroup(parent, "LastSpeech");
            var panel = lastSpeech.transform;
            var message = Dialogue(panel, "EndingDialogue");
            message.raycastTarget = true;
            var advance = message.gameObject.AddComponent<Button>();
            advance.transition = Selectable.Transition.None;
            advance.navigation = new Navigation { mode = Navigation.Mode.None };
            advance.onClick.AddListener(RevealLastSpeech);
            var plate = Frame(panel, "Inheritance", 212, 516, 244, 48, LanternPart.Nameplate).transform;
            nameBefore = CreateCurtain(plate, "OldName", 10);
            nameAfter = CreateCurtain(plate, "NewName", 10);
            formerTitle = Label(nameBefore, "SpeakerBefore", "강림차사", 122, 24, 238, 24, Gold);
            Label(nameAfter, "SpeakerAfter", "강림차사", 122, 24, 238, 24, Gold);
            lastWords = Label(panel, "FinalWords", "", 640, 613, 1080, 28, paper, 96);
            lastWords.alignment = TextAnchor.MiddleLeft;
        }

        private void StartFirstCommand()
        {
            if (!state.IsCleared || !closing || playingOrder) return;
            if (succession == null) BuildSuccession();
            playingOrder = true;
            orderTime = sceneTime = 0;
            speechIndex = -1;
            inputFrame = Time.frameCount;
            replayOrder.SetActive(false);
            recordPanel.gameObject.SetActive(false);
            recordPanel.interactable = false;
            judge.enabled = lastReaper.enabled = slash.enabled = aura.enabled = decree.enabled = false;
            foreach (var spark in ashes) spark.enabled = false;
            succession.gameObject.SetActive(true);
            harbor.PlayScore(HarborOpening.Score.Judgment);
            UpdateFirstCommand(0);
        }

        private void SkipEnding()
        {
            if (!playingOrder || inputFrame == Time.frameCount) return;
            FinishFirstCommand();
        }

        private void FinishFirstCommand()
        {
            playingOrder = false;
            inputFrame = Time.frameCount;
            StopSound();
            harbor.PlayScore(HarborOpening.Score.Silence);
            succession.gameObject.SetActive(false);
            ledger.gameObject.SetActive(false);
            recordPanel.gameObject.SetActive(true);
            replayOrder.SetActive(true);
            decree.enabled = true;
            decree.text = "강림차사    「 " + OpeningCommand + " 」";
            finalStage.alpha = 1;
            endingTime = 0;
            ShowLastRecord(0);
        }

        private void ShowLastRecord(float dt)
        {
            endingTime += dt;
            float reveal = Fade ? Mathf.Clamp01(endingTime / .84f) : 1;
            horizon.color = new Color(.02f, .02f, .07f, 1 - .56f * reveal);
            recordPanel.alpha = reveal;
            recordPanel.interactable = reveal >= 1;
            recordPanel.transform.localScale = Vector3.one;
            decree.color = new Color(Gold.r, Gold.g, Gold.b, reveal);
            judge.enabled = aura.enabled = true;
            int pose = Motion ? (int)(endingTime * 5) % 3 : 0;
            judge.uvRect = new Rect(pose / 8f, 0, .125f, 1);
            judge.color = new Color(1, 1, 1, reveal);
            judge.rectTransform.anchoredPosition = At(640, 227);
            judge.rectTransform.localScale = Vector3.one * .72f;
            aura.color = new Color(1, .53f, .13f, reveal * .65f);
            aura.rectTransform.anchoredPosition = At(640, 221);
        }

        private static float Progress(float time, float start, float end)
        {
            return Mathf.SmoothStep(0, 1, (time - start) / (end - start));
        }

        private float Movement(float start, float end)
        {
            if (Motion) return Progress(sceneTime, start, end);
            return sceneTime >= (start + end) * .5f ? 1 : 0;
        }

        private void UpdateFirstCommand(float dt)
        {
            float previousTime = sceneTime;
            float beforeName = orderTime;
            orderTime += dt;
            // 교지가 걷힌 뒤 본명이 돌아오는 동안 배와 인수인계 연출의 시계만 멈춘다.
            sceneTime = orderTime - Mathf.Clamp(orderTime - 10.4f, 0, NamePause);
            if (beforeName < 14.5f && orderTime >= 14.5f) Play(drops[0], .36f);
            if (beforeName < 15.2f && orderTime >= 15.2f) Play(drops[1], .28f);
            if (beforeName < 16.3f && orderTime >= 16.3f) Play(lastBell, .24f);
            if (sceneTime >= EndOfOrder)
            {
                FinishFirstCommand();
                return;
            }
            float t = sceneTime;
            finalStage.alpha = Fade && ledger.gameObject.activeSelf ? Progress(t, 0, .68f) : 1;
            if (finalStage.alpha >= 1 && ledger.gameObject.activeSelf) ledger.gameObject.SetActive(false);
            float change = Movement(ChangeStart, ChangeEnd);
            int tick = Motion ? (int)(orderTime * 6) : 0;
            PlayEndingSounds(previousTime);
            SpeakLastCommand(change);
            AnimateGate(t);
            AnimateLastFerry(t, tick);
            AnimateSuccession(t, change, tick);
            ReturnName();
            AnimateDecree();
            PassBottle();
            float night = Fade ? Progress(t, 31.4f, 32.86f) : t >= 32 ? 1 : 0;
            darkness.color = new Color(.006f, .011f, .027f, night);
            float caption = Fade ? Progress(t, 32.6f, 33.28f) * (1 - Progress(t, 34.85f, EndOfOrder)) : night;
            firstDay.color = new Color(paper.r, paper.g, paper.b, caption);
        }

        private void PlayEndingSounds(float before)
        {
            bool Crossed(float time) => before < time && sceneTime >= time;
            if (Crossed(1.4f)) Play(taxSeal, .56f);
            if (Crossed(3.5f)) Play(seal, .31f);
            if (Crossed(5)) Play(decreeSound, .49f);
            if (Crossed(7.1f)) Play(appointment, .38f);
            if (Crossed(11.4f)) Play(arrival, .36f);
            if (Crossed(13.6f)) Play(harbor.CrossingClip, .54f);
            if (Crossed(18.3f)) harbor.PlayScore(HarborOpening.Score.Silence);
            if (Crossed(20.14f)) Play(strokes[0], .25f);
            if (Crossed(20.9f)) Play(drops[0], .38f);
            if (Crossed(21.75f)) Play(drops[1], .28f);
            if (Crossed(ChangeStart)) Play(appointment, .38f);
            if (Crossed(29.45f)) Play(gather, .26f);
            if (Crossed(30.5f)) Play(seal, .41f);
            if (Crossed(31.25f)) Play(arrival, .24f);
            if (Crossed(32.85f)) Play(lastBell, .32f);
        }

        private string FinalLine(int index) =>
            index == 0 && !state.longRun ? "일곱 날을 다 채웠구나." : lastLines[index];

        private void ReturnName()
        {
            float t = orderTime;
            float lift = Motion ? Progress(t, 14.5f, 16.4f) : t >= 15.2f ? 1 : 0;
            float resolve = Fade ? Progress(t, 16.2f, 17.6f) : t >= 17 ? 1 : 0;
            float light = Progress(t, 14.3f, 14.9f) * (1 - Progress(t, 17.2f, 18.6f));
            releasedName.color = new Color(1, .73f, .26f, light);
            nameOnWater.color = new Color(1, .93f, .72f, light);
            nameOnWater.rectTransform.anchoredPosition = releasedName.rectTransform.anchoredPosition =
                At(296 + 378 * lift, 407 - 97 * lift - 58 * Mathf.Sin(lift * Mathf.PI));
            departing.color = new Color(1, 1, 1, 1 - resolve);
            freedFerryman.sprite = poses[Motion ? (int)(t * 5) % poses.Length : 0];
            freedFerryman.color = new Color(1, .92f, .75f, resolve);
            freedFerryman.rectTransform.anchoredPosition = departing.rectTransform.anchoredPosition;
            freedFerryman.rectTransform.localScale = departing.rectTransform.localScale;
            float bow = Motion ? Progress(t, 19.3f, 20.3f) * (1 - Progress(t, 20.7f, 21.55f)) : 0;
            freedFerryman.rectTransform.localRotation = Quaternion.Euler(0, 0, -9 * bow);
        }

        private static readonly float[] speechStarts = { 1.64f, 5.85f, 10.48f, 15.26f, 19.04f, 22.7f + NamePause };
        private static readonly float[] speechEnds = { 5.12f, 9.84f, 14.86f, 18.71f, 21.84f, 31.38f + NamePause };

        private void SpeakLastCommand(float change)
        {
            float t = orderTime;
            int line = 0;
            while (line + 1 < speechStarts.Length && t >= speechStarts[line + 1] - .38f) line++;
            float start = speechStarts[line];
            float end = speechEnds[line];
            float visibility = Fade ? Progress(t, start - .38f, start) * (1 - Progress(t, end - .4f, end)) :
                t >= start && t < end ? 1 : 0;
            lastSpeech.alpha = visibility;
            lastSpeech.blocksRaycasts = visibility > .5f;
            if (line != speechIndex)
            {
                speechIndex = line;
                glyphCount = 0;
                lastWords.text = "";
                formerTitle.text = line switch
                {
                    3 => "강 건너 목소리",
                    4 => "무진",
                    5 => "수석 차사",
                    _ => "강림차사"
                };
            }
            SweepCurtains(nameBefore, nameAfter, 244, 48, change);
            string sentence = FinalLine(line);
            int length = Mathf.FloorToInt((t - start) / .093f);
            if (line == 5)
            {
                // 첫 문장을 들려준 뒤 침묵을 두고 이름이 바뀔 때 뒷말을 잇는다.
                int pause = sentence.IndexOf('.') + 1;
                length = Mathf.Min(pause, length) + Mathf.Max(0, Mathf.FloorToInt((t - NamePause - 26.46f) / .123f));
            }
            length = Mathf.Min(length, sentence.Length);
            if (length > glyphCount)
            {
                glyphCount = length;
                lastWords.text = sentence.Substring(0, glyphCount);
                if (!char.IsWhiteSpace(sentence[length - 1]) && !effects.mute)
                    writing.PlayOneShot(strokes[length % 3], .3f);
            }
            speaking = visibility > 0 && glyphCount > 0 && glyphCount < sentence.Length &&
                (line != 5 || sceneTime < 23.6f || sceneTime > 26.46f);
        }

        private void RevealLastSpeech()
        {
            if (!playingOrder || !lastSpeech.blocksRaycasts) return;
            writing.Stop();
            lastWords.text = FinalLine(speechIndex);
            glyphCount = lastWords.text.Length;
        }

        private void AnimateGate(float t)
        {
            float open = Movement(9.9f, 12.4f) * (1 - Movement(13.1f, 15.5f));
            float fire = Motion ? Mathf.Sin(orderTime * 3) : 0;
            horizon.color = new Color(.015f, .026f, .085f, .33f + .18f * open + .14f * Movement(20, 23));
            gateFire.color = new Color(1, .4f, .12f, .26f + .68f * open + .05f * fire);
            gateFire.rectTransform.localScale = Vector3.one * (.68f + open * 1.65f);
            for (int i = 0; i < reflections.Length; i++)
            {
                float wave = Motion ? Mathf.Repeat(orderTime * .26f + i * .0833f, 1) : i / 12f;
                float ripple = Mathf.Sin(i * 39 + wave * 15);
                var glint = reflections[i];
                glint.rectTransform.anchoredPosition = At(675 + ripple * (24 + wave * 108), 413 + wave * 280);
                glint.rectTransform.sizeDelta = new Vector2(65 + wave * 145, 6 + 8 * open);
                glint.color = new Color(1, .51f, .17f, (.48f + .5f * open) * Mathf.Sin(wave * Mathf.PI));
            }
        }

        private void AnimateLastFerry(float t, int tick)
        {
            newBoat.gameObject.SetActive(t >= 13.4f);
            float approach = Movement(13.4f, 19.9f);
            float leave = Movement(30.4f, 33.2f);
            float bob = Motion ? Mathf.Round(4 * Mathf.Sin(t * 2.8f)) : 0;
            float scale = .24f + .83f * approach - .75f * leave;
            newBoat.anchoredPosition = At(679 + 123 * approach - 391 * leave,
                424 + 76 * approach + bob - 68 * leave);
            newBoat.localScale = Vector3.one * scale;
            lantern.color = new Color(1, .46f, .1f, .73f + bob * .033f);
            wake.color = new Color(.57f, .91f, 1, .24f);
            wake.rectTransform.localScale = Vector3.one * (1 + bob * .038f);
            passenger.sprite = recruit.sprite = poses[tick % poses.Length];
            float enter = Movement(18.7f, 20.46f);
            float bow = Movement(20.46f, 21.46f) * (1 - Movement(23.4f, 24.6f));
            passenger.color = new Color(.56f, .8f, 1, 1 - enter + leave);
            recruit.color = new Color(.58f, .8f, 1, enter * (1 - leave));
            recruit.rectTransform.anchoredPosition = At(1028 + 78 * (1 - enter), 344 + 29 * bow + bob);
            recruit.rectTransform.localRotation = Quaternion.Euler(0, 0, bow * 10);
        }

        private void AnimateSuccession(float t, float change, int tick)
        {
            int faceIndex = tick % 23 == 14 ? 3 : tick % 3;
            if (speaking && speechIndex != 3 && Motion && tick % 3 != 0) faceIndex += 4;
            departing.uvRect = inherited.uvRect = new Rect(faceIndex / 8f, 0, .125f, 1);
            float breath = Motion ? Mathf.Round(Mathf.Sin(orderTime * 2.16f) * 3) : 0;
            float retreat = Movement(11.62f, 14.98f);
            farewell.alpha = 1 - Movement(13.15f, 14.95f);
            departing.rectTransform.anchoredPosition = At(241 + retreat * 434,
                323 + 45 * retreat - 45 * Mathf.Sin(retreat * Mathf.PI) + breath);
            departing.rectTransform.localScale = Vector3.one * (1 - .88f * retreat);

            float takeSeat = Movement(14.5f, 19.78f);
            float stepUp = Movement(9.7f, 11.36f);
            float sit = Movement(19.48f, 20.33f);
            float lift = Movement(30.4f, 32.65f);
            float x = Mathf.Lerp(1044 - 92 * stepUp, 241, takeSeat);
            // 나루를 비출 때 책상과 가까운 인물을 함께 내려 먼 배가 보이게 한다.
            float riverView = Movement(13.1f, 15.5f) * (1 - Movement(18.6f, 20.37f));
            deskOffset = riverView * 296 + lift * 404;
            float y = 335 - 15 * stepUp + 5 * sit - breath + deskOffset;
            y += Mathf.Sin(takeSeat * Mathf.PI) * 46;
            successor.anchoredPosition = At(Mathf.Round(x), Mathf.Round(y));
            successor.localScale = Vector3.one * (1 - .11f * Mathf.Sin(takeSeat * Mathf.PI) - .05f * lift);
            heir.sprite = poses[tick % poses.Length];
            SweepCurtains(oldMask, robeMask, 384, 410, change);
            float glow = Mathf.Sin(change * Mathf.PI);
            beam.rectTransform.anchoredPosition = At(change * 384, 205);
            beam.color = new Color(1, .56f, .13f, .89f * glow);
            desk.anchoredPosition = At(640, 493 + deskOffset);
        }

        private void AnimateDecree()
        {
            for (int i = 0; i < paidSeals.Length; i++)
            {
                float strike = Movement(.44f + .16f * i, .64f + .16f * i);
                var face = paidSeals[i];
                face.color = Color.Lerp(new Color32(88, 65, 60, 255), new Color32(173, 32, 20, 255), strike);
                sealEdges[i].color = face.color;
                face.transform.parent.localScale = Vector3.one * (1 + .28f * Mathf.Sin(strike * Mathf.PI));
            }

            float turn = Movement(20.14f, 20.96f);
            historyPage.localScale = new Vector3(1 - turn, 1, 1);
            freshPage.localScale = new Vector3(turn, 1, 1);

            float drop = Movement(4.88f, 5.6f);
            float unroll = Movement(5.51f, 6.76f);
            float close = Movement(9.28f, 10.22f);
            float h = 34 + 454 * unroll * (1 - close);
            titleRoll.alpha = drop * (1 - close);
            ((RectTransform)titleRoll.transform).anchoredPosition = At(640, 215 - 313 * (1 - drop + close));
            rollTop.anchoredPosition = At(440, 16);
            rollBottom.anchoredPosition = At(440, h + 16);
            rollPage.rectTransform.sizeDelta = new Vector2(808, h);
            rollPage.uvRect = new Rect(0, 1 - h / 488, 1, h / 488);
            newWrit.alpha = Movement(6.41f, 6.95f) * (1 - Movement(9.07f, 9.49f));
        }

        private void PassBottle()
        {
            float putDown = Movement(2.38f, 3.52f);
            float pickUp = Movement(20.4f, 22.36f);
            float pass = Movement(29.35f, 30.52f);
            float depart = Movement(30.54f, 31.36f);
            float flight = Mathf.Sin(pass * Mathf.PI);
            float x = 944 - 648 * putDown + 122 * pickUp + 558 * pass;
            float y = 402 + deskOffset + 13 * putDown - 142 * Mathf.Sin(putDown * Mathf.PI) - 57 * pickUp + 69 * pass - 127 * flight;
            heirloom.rectTransform.anchoredPosition = At(Mathf.Round(x), Mathf.Round(y));
            heirloom.rectTransform.localRotation = Quaternion.Euler(0, 0, -13 * flight + 9 * Mathf.Sin(putDown * Mathf.PI));
            heirloom.rectTransform.localScale = Vector3.one * (1 + .37f * flight - .28f * pass);
            heirloom.color = new Color(1, 1, 1, 1 - depart);
        }
    }
}
