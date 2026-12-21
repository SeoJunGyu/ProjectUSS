using System;
using AfterRiver.Saves;
using UnityEngine;

namespace AfterRiver.Practice
{
    public enum VoyageStep
    {
        Invitation = 1, Signature = 2, Warning = 3,
        Coins = 4, Hairpin = 5, Bells = 6, Result = 7, NightBrief = 8
    }

    public enum VoyageCommand { Next, Skip, Left, Center, Right, Lower, Recover, Replay }

    [Serializable]
    public sealed class Dialogue
    {
        public string speaker, line;
    }

    [Serializable]
    public sealed class SalvageItem
    {
        public int id, mass, price;
        public string name, iconKey;
    }

    [Serializable]
    public sealed class PracticeBoard
    {
        public int columns;
        public int[] itemIds;
        public bool[] mistFlags;
    }

    [Serializable]
    public sealed class RunRules
    {
        public int baseCapacity, attemptsPerNight, bonusHalfSteps, mistPriceMultiplier;
        public float chainIntervalSeconds;
    }

    [Serializable]
    public sealed class Night
    {
        public string label, title;
        public int fare;
    }

    public struct Haul
    {
        public int first, count, price, mass, bonus;
        public bool mist;
        public SalvageItem item;
    }

    public sealed class PracticeRules
    {
        [Serializable]
        private sealed class Table<T>
        {
            public T[] rows = Array.Empty<T>();
        }

        private readonly PracticeBoard board;
        private readonly SalvageItem[] items;
        private readonly Dialogue[] story;
        public RunRules Rules { get; }
        public Night FirstNight { get; }

        public PracticeRules(string boards, string objects, string rules, string prologue, string nights)
        {
            board = JsonUtility.FromJson<Table<PracticeBoard>>(boards).rows[0];
            items = JsonUtility.FromJson<Table<SalvageItem>>(objects).rows;
            Rules = JsonUtility.FromJson<Table<RunRules>>(rules).rows[0];
            story = JsonUtility.FromJson<Table<Dialogue>>(prologue).rows;
            FirstNight = JsonUtility.FromJson<Table<Night>>(nights).rows[0];
        }

        public static VoyageProgress StartNewRun(int id) => new VoyageProgress
        {
            voyageId = id, night = 1, step = (int)VoyageStep.Invitation, selectedColumn = -1
        };

        public Dialogue GetLine(int step) => story[step - 1];
        public static int Floor(VoyageProgress state) => state.step - (int)VoyageStep.Coins;
        public static bool IsPractice(VoyageProgress state) => Floor(state) >= 0 && Floor(state) < 3;
        public static int Amount(VoyageProgress state) => state.basePrice * (2 + state.bonusHalfSteps) / 2;

        public SalvageItem ItemAt(int floor, int column)
        {
            int id = board.itemIds[floor * board.columns + column];
            foreach (var item in items)
            {
                if (item.id == id)
                {
                    return item;
                }
            }
            throw new InvalidOperationException($"아이템 ID {id} 누락");
        }

        public bool IsMist(int floor, int column) => board.mistFlags[floor * board.columns + column];

        public Haul CalculateHaul(int floor, int column)
        {
            var item = ItemAt(floor, column);
            bool mist = IsMist(floor, column);
            int first = column;
            int last = column;
            if (!mist)
            {
                while (first > 0 && !IsMist(floor, first - 1) && ItemAt(floor, first - 1).id == item.id)
                {
                    first--;
                }

                while (last + 1 < board.columns && !IsMist(floor, last + 1) && ItemAt(floor, last + 1).id == item.id)
                {
                    last++;
                }
            }

            int count = last - first + 1;
            return new Haul
            {
                item = item, first = first, count = count, mist = mist,
                mass = item.mass * count,
                price = item.price * count * (mist ? Rules.mistPriceMultiplier : 1),
                bonus = (count - 1) * Rules.bonusHalfSteps
            };
        }

        public bool CanChoose(int floor, int column)
        {
            if (column < 0 || column >= board.columns)
            {
                return false;
            }

            return floor switch
            {
                0 => CalculateHaul(floor, column).first == 0,
                1 => column == 1,
                2 => column == 1 || column == 2,
                _ => false
            };
        }

        // 미리보기에는 값 형식 복사본을 넘긴다. 확정한 경우에만 같은 결과를 저장한다.
        public VoyageProgress Preview(VoyageProgress state)
        {
            var haul = CalculateHaul(Floor(state), state.selectedColumn);
            state.mass += haul.mass;
            state.basePrice += haul.price;
            state.bonusHalfSteps += haul.bonus;
            return state;
        }

        public bool TryExecute(VoyageProgress current, VoyageCommand command, out VoyageProgress next)
        {
            next = current;
            var step = (VoyageStep)current.step;
            if (step >= VoyageStep.Invitation && step <= VoyageStep.Warning)
            {
                if (command != VoyageCommand.Next && command != VoyageCommand.Skip)
                {
                    return false;
                }

                next.step = command == VoyageCommand.Skip ? (int)VoyageStep.Coins : current.step + 1;
            }
            else if (IsPractice(current))
            {
                int floor = Floor(current);
                if (command >= VoyageCommand.Left && command <= VoyageCommand.Right)
                {
                    int column = (int)command - (int)VoyageCommand.Left;
                    if (column == current.selectedColumn || !CanChoose(floor, column))
                    {
                        return false;
                    }
                    next.selectedColumn = column;
                }
                else if (command == VoyageCommand.Recover && step == VoyageStep.Bells)
                {
                    next.selectedColumn = -1;
                    next.step = (int)VoyageStep.Result;
                }
                else if (command == VoyageCommand.Lower && CanChoose(floor, current.selectedColumn))
                {
                    var haul = Preview(current);
                    if (haul.mass > Rules.baseCapacity)
                    {
                        return false;
                    }

                    next = haul;
                    next.step++;
                    if (next.step != (int)VoyageStep.Result)
                    {
                        next.selectedColumn = -1;
                    }
                }
                else
                {
                    return false;
                }
            }
            else if ((step == VoyageStep.Result && command == VoyageCommand.Next) ||
                     ((step == VoyageStep.Result || step == VoyageStep.NightBrief) && command == VoyageCommand.Replay))
            {
                // 연습 수익은 뱃삯과 분리한다. 첫째 밤의 첫 시도는 항상 빈 짐으로 시작한다.
                next = StartNewRun(current.voyageId);
                next.step = command == VoyageCommand.Replay ? (int)VoyageStep.Coins : (int)VoyageStep.NightBrief;
            }
            else
            {
                return false;
            }

            next.actionId = current.actionId + 1;
            return true;
        }
    }
}
