using System;
using System.Collections.Generic;
using System.Linq;

namespace Go
{
    public class KillerFormationHelper
    {
        #region killer formation functions
        static Dictionary<int, List<Func<Board, Group, Boolean>>> killerFormationFuncs;
        public static Dictionary<int, List<Func<Board, Group, Boolean>>> KillerFormationFuncs
        {
            get
            {
                if (killerFormationFuncs == null)
                {
                    killerFormationFuncs = new Dictionary<int, List<Func<Board, Group, Boolean>>>();
                    killerFormationFuncs.Add(4, new List<Func<Board, Group, Boolean>>() { OneByThreeFormation, BoxFormation, CrowbarEdgeFormation, StraightFourFormation, TwoByTwoSuicidalFormation, BentFourCornerFormation });
                    killerFormationFuncs.Add(5, new List<Func<Board, Group, Boolean>>() { KnifeFiveFormation, CrowbarFiveFormation, BentFiveFormation });
                    killerFormationFuncs.Add(6, new List<Func<Board, Group, Boolean>>() { FlowerSixFormation, KnifeSixFormation, CornerSixFormation, RectangleSixFormation });
                    killerFormationFuncs.Add(7, new List<Func<Board, Group, Boolean>>() { FlowerSevenFormation, OddSevenFormation });
                }
                return killerFormationFuncs;
            }
        }

        /// <summary>
        /// Is killer formation from func.
        /// One-by-three formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_Corner_A8" />
        /// Crowbar edge formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_Q6710" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_TianLongTu_Q16738" />
        /// Two-by-two formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_A40" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_TianLongTu_Q16738_2" />
        /// Straight four formation <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31471_5" />
        /// Bent four corner formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_Nie20" />
        /// Knife five formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_Corner_A113" />
        /// Crowbar five formation --Three-by-two formation (two liberties) <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_Corner_A132" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31471_4" />
        /// - Corner formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_Corner_A67_4" />
        /// Bent five formation <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31682_2" />
        /// - T side formation (two liberties) <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31471" />
        /// - One-by-four side formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_Side_B32" />
        /// Corner six formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_A38" />
        /// Flower six formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_TianLongTu_Q16859" />
        /// Knife six formation <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31682" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31682_3" />
        /// - Two-by-four side formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WuQingYuan_Q31682" />
        /// Flower seven formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_B3" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_TianLongTu_Q2413_2" /> 
        /// Odd seven formation <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31471_6" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31471_7" />
        /// </summary>
        public static Boolean IsKillerFormationFromFunc(Board tryBoard, Group group = null)
        {
            if (group == null) group = tryBoard.MoveGroup;
            else group = tryBoard.GetCurrentGroup(group);
            int contentCount = group.Points.Count;
            if (!KillerFormationFuncs.ContainsKey(contentCount)) return false;
            List<Func<Board, Group, Boolean>> funcs = KillerFormationFuncs[contentCount];
            Func<Board, Group, Boolean> killerFunc = funcs.FirstOrDefault(func => func(tryBoard, group));
            if (killerFunc != null)
                return true;
            return false;
        }

        /// <summary>
        /// Dead formation in both alive.
        /// </summary>
        public static (Boolean, Board) DeadFormationInBothAlive(Board board, Group killerGroup, int libertyCount = 2, int requiredCount = 1)
        {
            Content c = killerGroup.Content;
            List<Point> emptyPoints = killerGroup.Points.Where(t => board[t] == Content.Empty).ToList();
            if (emptyPoints.Count != libertyCount)
                return (false, null);
            if (emptyPoints.Any(n => !board.GetStoneNeighbours(n).Any(s => board[s] == c)))
                return (false, null);

            return TryKillFormation(board, c, emptyPoints, requiredCount);
        }

        /// <summary>
        /// Try kill formation. Make move at each liberty to test if formation created.
        /// </summary>
        public static (Boolean, Board) TryKillFormation(Board board, Content c, IEnumerable<Point> emptyPoints, int requiredCount = 1)
        {
            int count = 0;
            foreach (Board b in GameHelper.GetMoveBoards(board, emptyPoints, c))
            {
                if (!IsKillerFormationFromFunc(b)) continue;
                if (b.CapturedList.Any()) continue;
                count++;
                if (count >= requiredCount)
                    return (true, b);
            }
            return (false, null);
        }

        /// <summary>
        /// Essential suicidal killer formation.
        /// Check suicide at eye point <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_Side_B19" />
        /// Check if real eye found in neighbour groups <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario5dan27" />
        /// Check covered eye at non-killable group <see cref="UnitTestProject.RedundantEyeFillerTest.RedundantEyeFillerTest_Scenario_AncientJapanese_B6" />
        /// </summary>
        public static Boolean EssentialSuicidalKillerFormation(GameTryMove tryMove)
        {
            Board currentBoard = tryMove.CurrentGame.Board;
            Board tryBoard = tryMove.TryGame.Board;
            Point move = tryMove.Move;
            Content c = tryBoard.MoveGroup.Content;

            if (!tryMove.MoveConnectAndDie) return false;
            Board captureBoard = tryMove.CaptureBoard;

            //check multipoint snapback after capture
            if (MultipointSnapbackAfterCapture(tryBoard, captureBoard))
                return true;

            //check suicide at eye point
            if (tryBoard.MoveGroupLiberties == 2 && EyeHelper.FindEye(currentBoard, move, c) && LinkHelper.GetPreviousMoveGroup(currentBoard, tryBoard).All(n => n.Liberties.Count > 1))
                return false;

            //check non killable group
            if (WallHelper.TargetWithAnyNonKillableGroup(tryBoard) && !RedundantMoveHelper.CheckSuicideInTwoPointCoveredEye(tryMove))
                return false;

            //find killer formation
            if (!FindSuicidalKillerFormation(tryMove, captureBoard))
                return false;

            //check real eye in neighbour groups
            if (EyeHelper.CheckRealEyeInNeighbourGroups(tryBoard, captureBoard))
                return false;

            //check link to external group
            if (IsLinkToExternalGroup(tryBoard, currentBoard, captureBoard))
                return false;
            return true;
        }

        /// <summary>
        /// Multipoint snapback after capture
        /// One liberty <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_TianLongTu_Q15054" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_B3_4" />
        /// Two liberties <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario1dan4_2" />
        /// <see cref="UnitTestProject.RedundantEyeFillerTest.RedundantEyeFillerTest_Scenario_WuQingYuan_Q31435" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_Q18710" />
        /// </summary>
        public static Boolean MultipointSnapbackAfterCapture(Board tryBoard, Board captureBoard)
        {
            Content c = tryBoard.MoveGroup.Content;
            if (WholeGroupDying(tryBoard)) return false;
            if (tryBoard.MoveGroupLiberties == 1)
            {
                if (captureBoard.MoveGroup.Points.Count > 1 && ImmovableHelper.CheckConnectAndDie(captureBoard))
                    return true;
            }
            else if (tryBoard.MoveGroupLiberties == 2)
            {
                Group weakGroup = tryBoard.GetNeighbourGroups().FirstOrDefault(n => n.Points.Count >= 2 && n.Liberties.Count == 2 && ImmovableHelper.CheckConnectAndDie(tryBoard, n));
                if (weakGroup != null && ImmovableHelper.CheckConnectAndDie(captureBoard, weakGroup))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Find suicidal killer formation.        
        /// Check one empty space left <see cref="UnitTestProject.DailyGoProblems.DailyGoProblems_20250420_7" />
        /// Check is covered <see cref="UnitTestProject.SuicidalRedundantMoveTest.CoveredEyeMoveTest_Scenario_WuQingYuan_Q31469" />
        /// Check for snapback <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WindAndTime_Q30234" />
        /// Corner three formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_Q18860" />
        /// </summary>
        private static Boolean FindSuicidalKillerFormation(GameTryMove tryMove, Board captureBoard)
        {
            Point move = tryMove.Move;
            Board currentBoard = tryMove.CurrentGame.Board;
            Board tryBoard = tryMove.TryGame.Board;
            Content c = tryBoard.MoveGroup.Content;
            if (tryBoard.MoveGroupLiberties > 2)
                return false;

            int moveCount = tryBoard.MoveGroup.Points.Count;
            if (moveCount == 2)
            {
                //check one empty space left
                if (SuicideMoveValidWithOneEmptySpaceLeft(tryBoard))
                    return true;

                //check is covered
                if (EyeHelper.IsCovered(tryBoard, move, c.Opposite()))
                    return true;

                //two-point atari move
                if (TwoPointAtariMove(tryBoard, captureBoard))
                    return true;

                //two-point suicide with liberty
                if (TwoPointSuicideWithLiberty(tryBoard, captureBoard))
                    return true;

                //check for snapback
                if (ImmovableHelper.CheckSnapbackFromMove(tryBoard))
                    return true;

                //suicide for liberty fight
                if (SuicideForLibertyFight(tryBoard, currentBoard))
                    return true;

                //suicidal end move
                if (SuicidalEndMove(tryBoard, currentBoard))
                    return true;
            }
            else if (moveCount == 3)
            {
                //check one empty space left
                if (SuicideMoveValidWithOneEmptySpaceLeft(tryBoard))
                    return true;

                //move group binding
                if (ThreePointMoveBinding(tryBoard, currentBoard))
                    return true;

                //check atari for two liberty group
                if (CheckAtariForTwoLibertyGroup(tryBoard))
                    return true;

                //corner three formation
                if (CornerThreeFormation(tryBoard))
                    return true;

                //bent three
                if (BentThreeSuicideAtCoveredEye(tryBoard, captureBoard))
                    return true;

                //suicide for liberty fight
                if (SuicideForLibertyFight(tryBoard, currentBoard))
                    return true;

                //suicidal end move
                if (SuicidalEndMove(tryBoard, currentBoard))
                    return true;
            }
            else
            {
                //check killer formation from functions
                if (IsKillerFormationFromFunc(tryBoard))
                {
                    //check kill group extension
                    if (CheckRedundantKillGroupExtension(tryMove, captureBoard))
                        return false;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Check redundant kill group extension.
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_Corner_A8" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_Corner_A113" />
        /// Check move liberty <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_Corner_B41_2" />
        /// Whole group dying <see cref="UnitTestProject.RedundantEyeFillerTest.RedundantEyeFillerTest_Scenario_GuanZiPu_A36" />
        /// Bent four corner formation <see cref="UnitTestProject.BentFourTest.BentFourTest_Scenario7kyu26_3" />
        /// Corner six formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_A38" />
        /// Check three-point group <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WindAndTime_Q30358_4" />
        /// Check move diagonals <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_TianLongTu_Q16605" />
        /// Check two liberty group <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_A2Q28_101Weiqi_2" />
        /// Check grid dimension changed <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_Corner_A113_2" />
        /// Two kill formations <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_XuanXuanGo_A54" />
        /// Check atari for one liberty group <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_A40" />
        /// Check atari for two liberty group <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_20261113_8" />
        /// Check end point extension <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31471_8" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31471_9" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31471_10" />
        /// Check both alive <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_XuanXuanGo_A151_101Weiqi" />
        /// </summary>
        private static Boolean CheckRedundantKillGroupExtension(GameTryMove tryMove, Board captureBoard)
        {
            Point move = tryMove.Move;
            Board currentBoard = tryMove.CurrentGame.Board;
            Board tryBoard = tryMove.TryGame.Board;
            Content c = tryBoard.MoveGroup.Content;
            //move group binding
            List<Group> previousGroups = LinkHelper.GetPreviousMoveGroup(currentBoard, tryBoard);
            if (previousGroups.Count > 1)
                return false;

            //check move liberty
            List<Point> liberties = tryBoard.GetMoveLiberties();
            if (liberties.Any())
            {
                if (SuicideMoveValidWithOneEmptySpaceLeft(tryBoard))
                    return false;
                if (tryBoard.MoveGroupLiberties == 2 && liberties.Any(n => EyeHelper.FindEye(tryBoard, n, c)))
                    return false;
            }

            //bent four corner formation
            if (BentFourCornerFormation(tryBoard) && UniquePatternsHelper.CheckForBentFour(currentBoard))
                return true;

            //whole group dying
            if (WholeGroupDying(tryBoard))
            {
                if (SuicidalEndMove(tryBoard, currentBoard))
                    return false;
                return true;
            }

            //corner six formation
            if (KillerFormationHelper.CornerSixFormation(tryBoard))
                return false;

            //check previous group for killer formation
            Group previousGroup = previousGroups.First();
            Boolean previousKillerFormation = IsKillerFormationFromFunc(currentBoard, previousGroup);
            if (tryBoard.MoveGroupLiberties == 1)
            {
                if (previousKillerFormation) return true;
                //check three-point group
                if (previousGroup.Points.Count == 3 && !LinkHelper.GetDiagonalGroups(tryBoard).Any() && !tryBoard.GetMoveLiberties().Any())
                    return true;
            }
            //check move diagonals
            if (tryBoard.MoveGroupLiberties == 2 && LinkHelper.GetMoveDiagonals(tryBoard).Any())
                return false;

            //check two liberty group
            if (tryBoard.MoveGroupLiberties == 2 && previousKillerFormation)
            {
                Boolean rc = tryBoard.IsPointNextToCorner() && previousGroup.Liberties.Any(n => tryBoard.IsPointNextToCorner(n));
                return !rc;
            }

            //check grid dimension changed
            if (!previousKillerFormation && !GridDimensionChanged(previousGroup.Points, tryBoard.MoveGroup.Points))
                return false;

            //check atari for one liberty group
            if (tryBoard.MoveGroupLiberties == 1 && tryBoard.AtariTargets.Any() && captureBoard.MoveGroupLiberties == 2)
            {
                IEnumerable<Board> moveBoards = GameHelper.GetMoveBoards(captureBoard, captureBoard.MoveGroup.Liberties, c);
                if (moveBoards.Any(n => n.MoveGroupLiberties > 1 && n.GetGroupsFromStoneNeighbours().Count > 1))
                    return false;
            }

            //check atari for two liberty group
            if (CheckAtariForTwoLibertyGroup(tryBoard))
                return false;

            //check end point extension
            if (previousGroup.Points.Count >= 4 && CheckAnyEndPointCovered(tryBoard, tryBoard.MoveGroup))
                return false;

            //check both alive
            if (tryBoard.MoveGroupLiberties == 2 && tryBoard.GetMoveLiberties().Any() && GroupHelper.GetDirectKillerGroup(tryBoard, move, c.Opposite()) != null)
            {
                Board opponentBoard = tryMove.OpponentMove.TryGame.Board;
                Group kgroup = GroupHelper.GetDirectKillerGroup(opponentBoard, opponentBoard.GetMoveLiberties().First(), c.Opposite());
                if (kgroup != null && BothAliveHelper.CheckForBothAlive(opponentBoard, kgroup))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Check atari for two liberty group.
        /// <see cref="UnitTestProject.DailyGoProblems.DailyGoProblems_20261229_7" />
        /// </summary>
        public static Boolean CheckAtariForTwoLibertyGroup(Board tryBoard)
        {
            Content c = tryBoard.MoveGroup.Content;
            if (tryBoard.MoveGroupLiberties == 2 && tryBoard.AtariTargets.Any(n => !ImmovableHelper.UnescapableGroup(tryBoard, n).Item1))
            {
                Board b = KillerFormationHelper.TryKillFormation(tryBoard, c, tryBoard.MoveGroup.Liberties).Item2;
                if (b != null && b.MoveGroup.Points.Any(n => SuicideMoveValidWithOneEmptySpaceLeft(b, n)))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Suicidal end move.
        /// Check first point <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_Corner_A67" />
        /// Check killer formation <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_TianLongTu_Q16693" />
        /// </summary>
        public static Boolean SuicidalEndMove(Board tryBoard, Board currentBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            //check whole group dying
            if (!WholeGroupDying(tryBoard)) return false;

            //check first point
            List<Group> previousGroups = LinkHelper.GetPreviousMoveGroup(currentBoard, tryBoard);
            if (previousGroups.Count != 1) return false;
            Group group = previousGroups.First();
            if (group.Liberties.Count != 2) return false;
            Point q = group.Liberties.First(p => !p.Equals(move));
            Boolean rc = IsFirstPoint(currentBoard, move, q);
            if (tryBoard.MoveGroup.Points.Count <= 3) return rc;
            if (rc)
                return true;
            //check killer formation
            Board b = currentBoard.MakeMoveOnNewBoard(q, c);
            if (!IsKillerFormationFromFunc(b))
                return true;
            return false;
        }

        /// <summary>
        /// Is first point.
        /// </summary>
        public static Boolean IsFirstPoint(Board board, Point p, Point q)
        {
            return (p.x + p.y * board.SizeX) < (q.x + q.y * board.SizeX);
        }

        /// <summary>
        /// Whole group dying.
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_B3" />
        /// </summary>
        public static Boolean WholeGroupDying(Board tryBoard)
        {
            Content c = tryBoard.MoveGroup.Content;
            if (tryBoard.MoveGroupLiberties != 1 || !tryBoard.IsAtariMove) return false;
            List<Group> ngroups = tryBoard.GetNeighbourGroups();
            if (ngroups.Count != 1) return false;
            Point liberty = tryBoard.MoveGroup.Liberties.First();
            if (tryBoard.GetGroupsFromStoneNeighbours(liberty, c).Except(ngroups).Any()) return false;
            if (tryBoard.GetGroupsFromStoneNeighbours(liberty, c.Opposite()).Any(n => !n.Equals(tryBoard.MoveGroup))) return false;
            return true;
        }

        /// <summary>
        /// Suicide move valid with one empty space, surrounded by opponent stones.
        /// Move group with three points <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario1kyu29" />
        /// Move group binding <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_Weiqi101_B19_2" />
        /// Check covered <see cref="UnitTestProject.DailyGoProblems.DailyGoProblems_20221025_2" />
        /// </summary>
        public static Boolean SuicideMoveValidWithOneEmptySpaceLeft(Board tryBoard, Point? move = null)
        {
            if (move == null) move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;

            foreach (Point p in tryBoard.GetMoveLiberties(move))
            {
                Boolean rc = tryBoard.GetStoneNeighbours(p).Where(q => !q.Equals(move)).All(q => tryBoard[q] == c.Opposite());
                if (!rc) continue;
                //check covered
                if (tryBoard.GetGroupAt(move.Value).Points.Count == 1 && EyeHelper.IsCovered(tryBoard, p, c.Opposite()) && !tryBoard.OneLibertyNeighbourGroup(p, c).Any())
                    continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Suicide move group with one empty space left.
        /// <see cref="UnitTestProject.DailyGoProblems.DailyGoProblems_20260912_8" />
        /// </summary>
        public static Boolean SuicideMoveGroupWithOneEmptySpaceLeft(Board tryBoard)
        {
            if (tryBoard.MoveGroup.Points.Count <= 2 && tryBoard.MoveGroupLiberties == 2)
            {
                if (tryBoard.MoveGroup.Points.Any(n => SuicideMoveValidWithOneEmptySpaceLeft(tryBoard, n)))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Is link to external group.
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_XuanXuanQiJing_Weiqi101_18410" />
        /// Connect three or more groups <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_B3" />
        /// Check redundant covered eye <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_TianLongTu_Q16693_2" />
        /// Check connect and die <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WindAndTime_Q30403" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_A4Q11_101Weiqi_2" />
        /// Corner three formation <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_Q18860" />
        /// Two point atari move <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_A82_101Weiqi" />
        /// No lost groups <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_Weiqi101_18402_2" />
        /// Single lost group <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WuQingYuan_Q31682" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_TianLongTu_Q17154" />
        /// </summary>
        private static Boolean IsLinkToExternalGroup(Board tryBoard, Board currentBoard, Board captureBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            Point liberty = tryBoard.MoveGroup.Liberties.First();
            //connect three or more groups
            List<Group> previousGroups = LinkHelper.GetPreviousMoveGroup(currentBoard, tryBoard);
            if (previousGroups.Count >= 3) return false;
            //check redundant covered eye
            if (previousGroups.Count == 2 && EyeHelper.FindCoveredEye(currentBoard, move, c) && previousGroups.Any(n => n.Points.Count > 1 && !ImmovableHelper.CheckConnectAndDie(currentBoard, n)))
                return true;

            //check connect and die
            (Boolean connectAndDie, Board linkBoard) = ImmovableHelper.ConnectAndDieMove(currentBoard, liberty, c, true, false);
            if (connectAndDie || linkBoard == null) return false;
            //ensure link for groups
            if (!LinkHelper.IsAbsoluteLinkForGroups(currentBoard, linkBoard)) return false;
            //connected to external group not from previous move group
            List<Group> linkGroups = LinkHelper.GetPreviousMoveGroup(currentBoard, linkBoard);
            if (!linkGroups.Except(previousGroups).Any()) return false;
            //corner three formation
            if (CornerThreeFormation(tryBoard)) return false;
            //two point atari move
            if (TwoPointAtariMove(tryBoard, captureBoard)) return false;
            //saved groups
            List<Group> savedGroups = linkGroups.Intersect(previousGroups).ToList();
            if (savedGroups.Count == 0)
                return false;
            //no lost groups
            List<Group> lostGroups = previousGroups.Except(savedGroups).ToList();
            if (lostGroups.Count == 0)
                return true;
            //single lost group
            if (lostGroups.Count == 1 && lostGroups.First().Points.Count <= 2)
                return true;
            return false;
        }

        /// <summary>
        /// Check ko fight after suicidal.
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_A23" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_A36" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_A2Q71_101Weiqi" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31498" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WuQingYuan_Q30935_2" />
        /// </summary>
        public static Boolean CheckKoFightAfterSuicidal(Board tryBoard, Board capturedBoard)
        {
            if (tryBoard.MoveGroup.Points.Count == 1 || tryBoard.MoveGroupLiberties > 1) return false;
            if (tryBoard.CapturedList.Count == 0) return false;
            if (!WallHelper.IsHostileGroup(capturedBoard))
                return true;
            return false;
        }

        /// <summary>
        /// Suicide for liberty fight.
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_A40_2" />
        /// Both alive <see cref="UnitTestProject.BothAliveTest.BothAliveTest_Scenario_WuQingYuan_Q15126_2" />
        /// <see cref="UnitTestProject.BothAliveTest.BothAliveTest_Scenario_WuQingYuan_Q15126_3" />
        /// Not both alive <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_A40_3" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WindAndTime_Q30215_2" />
        /// Two target groups <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WindAndTime_Q30215_3" />
        /// <see cref="UnitTestProject.BothAliveTest.BothAliveTest_Scenario_GuanZiPu_B18_4" />
        /// Check killer ko within killer group <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_A28_101Weiqi_2" />
        /// Ko move on external liberty <see cref="UnitTestProject.DailyGoProblems.DailyGoProblems_20221024_5" />
        /// </summary>
        public static Boolean SuicideForLibertyFight(Board tryBoard, Board currentBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            if (tryBoard.MoveGroupLiberties != 1) return false;
            //suicide within killer group
            Group killerGroup = GroupHelper.GetDirectKillerGroup(currentBoard, move, c.Opposite());
            if (killerGroup == null || killerGroup.Points.Count != tryBoard.MoveGroup.Points.Count + 1) return false;

            List<Group> targetGroups = currentBoard.GetNeighbourGroups(killerGroup);
            //get only one move within killer group
            if (targetGroups.Count == 1)
            {
                Boolean firstPoint = KillerFormationHelper.FirstPointInKillerGroup(currentBoard, killerGroup).Equals(move);
                if (!firstPoint) return false;
            }

            foreach (Group targetGroup in targetGroups)
            {
                //get external liberty
                List<Point> externalLiberties = targetGroup.Liberties.Where(n => GroupHelper.GetDirectKillerGroup(currentBoard, n, c.Opposite()) != killerGroup).ToList();
                if (externalLiberties.Count != 1) continue;
                Point liberty = externalLiberties.First();
                if (!ImmovableHelper.IsSuicidalMove(tryBoard, liberty, c.Opposite()))
                    continue;
                List<Group> groups = currentBoard.GetGroupsFromStoneNeighbours(liberty, c.Opposite());
                if (groups.Any(n => ImmovableHelper.EscapeCaptureLink(currentBoard, n)))
                    continue;

                if (KoHelper.IsKoFight(tryBoard, liberty, c.Opposite()).Item1)
                {
                    //check killer ko within killer group
                    if (targetGroups.Any(n => WallHelper.TargetWithAnyNonKillableGroup(currentBoard, n)))
                        continue;
                }
                else
                {
                    if (!groups.Any(n => n.Liberties.Any(s => !s.Equals(liberty))))
                        continue;
                    if (!groups.Any(n => targetGroup.Liberties.Count >= n.Liberties.Count - 1 && !WallHelper.IsNonKillableGroup(currentBoard, n)))
                        continue;
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// Two-point suicide with liberty.
        /// <see cref="UnitTestProject.RedundantEyeFillerTest.RedundantEyeFillerTest_Scenario_WuQingYuan_Q16508" />
        /// Check move diagonals <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_A2" />
        /// Check capture move liberty <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_B57" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_A48" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_TianLongTu_Q17250" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_Q18472" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_A41" />
        /// </summary>
        public static Boolean TwoPointSuicideWithLiberty(Board tryBoard, Board captureBoard)
        {
            if (tryBoard.MoveGroupLiberties > 1) return false;
            if (!tryBoard.GetMoveLiberties().Any()) return false;

            //check move diagonals
            if (LinkHelper.GetMoveDiagonals(tryBoard).Any())
                return true;

            //check capture move liberty
            if (EyeHelper.CheckCaptureMoveLiberty(tryBoard, captureBoard).Item1)
                return true;

            return false;
        }

        /// <summary>
        /// Two point atari move.
        /// Check for three groups <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WuQingYuan_Q30935" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WindAndTime_Q2757_2" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_A82_101Weiqi" />
        /// <see cref="UnitTestProject.RedundantEyeFillerTest.RedundantEyeFillerTest_Scenario_TianLongTu_Q15017" />
        /// Check snapback <see cref="UnitTestProject.CoveredEyeMoveTest.CoveredEyeMoveTest_Scenario_WuQingYuan_Q31469" />
        /// </summary>
        public static Boolean TwoPointAtariMove(Board tryBoard, Board captureBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            if (tryBoard.MoveGroup.Points.Count != 2 || tryBoard.MoveGroupLiberties != 1 || !tryBoard.IsAtariMove) return false;
            //check for three groups
            if (ThreeOpponentGroupsAtMove(tryBoard))
                return true;

            Board b = captureBoard.MakeMoveOnNewBoard(move, c);
            if (b == null || b.AtariTargets.Count == 0) return false;
            //check snapback
            List<Point> diagonals = ImmovableHelper.GetDiagonalsOfTigerMouth(b, move, c.Opposite());
            if (diagonals.Any(n => b[n] == c) && ImmovableHelper.IsSuicidalOnCapture(b).Item1)
                return true;
            //check one point atari move
            return OnePointAtariMove(b, captureBoard);
        }

        /// <summary>
        /// One point atari move.
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WuQingYuan_Q31672" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WuQingYuan_Q31428" />
        /// </summary>
        public static Boolean OnePointAtariMove(Board b, Board board)
        {
            Content c = b.MoveGroup.Content;
            if (b.AtariTargets.Count != 1) return false;
            Group atariTarget = b.AtariTargets.First();
            if (atariTarget.Points.Count != 1) return false;

            if (b.MoveGroup.Points.Count == 1 && GroupHelper.CheckKillerGroupPoints(b, b.Move.Value, c.Opposite()) == null)
                return false;
            Point q = atariTarget.Liberties.First();
            if (EyeHelper.FindNonSemiSolidEye(board, q, c.Opposite()))
                return true;
            List<Point> emptyPoints = b.GetMoveLiberties(q);
            if (emptyPoints.Count != 1) return false;

            if (GroupHelper.CheckKillerGroupPoints(b, q, c.Opposite()) != null && EyeHelper.IsCovered(b, emptyPoints.First(), c.Opposite()))
                return true;
            return false;
        }

        /// <summary>
        /// Three opponent groups at move.
        /// Check non semi solid eye <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WindAndTime_Q30302" />
        /// </summary>
        public static Boolean ThreeOpponentGroupsAtMove(Board tryBoard, Point? eyePoint = null)
        {
            Content c = tryBoard.MoveGroup.Content;
            if (eyePoint == null) eyePoint = tryBoard.Move.Value;
            if (!tryBoard.PointWithinMiddleArea(eyePoint)) return false;
            //check three opponent groups
            if (tryBoard.GetGroupsFromStoneNeighbours(eyePoint).Count != 3) return false;
            //check diagonals of tiger mouth
            List<Point> diagonalPoints = ImmovableHelper.GetDiagonalsOfTigerMouth(tryBoard, eyePoint.Value, c.Opposite());
            foreach (Point d in diagonalPoints)
            {
                if (KoHelper.IsKoFight(tryBoard, d, c.Opposite()).Item1)
                    return false;
                if (tryBoard[d] == c && ImmovableHelper.CheckConnectAndDie(tryBoard, tryBoard.GetGroupAt(d)))
                    return false;
                if (ImmovableHelper.IsImmovablePoint(tryBoard, d, c.Opposite()))
                {
                    //check non semi solid eye
                    if (tryBoard.MoveGroup.Points.Count == 2 && EyeHelper.FindNonSemiSolidEye(tryBoard, d, c.Opposite()))
                        continue;
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Three point move binding.
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_A28" />
        /// Return first point <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WindAndTime_Q30256" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_XuanXuanGo_A7" />
        /// Check covered eye <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_Weiqi101_18402_2" />
        /// </summary>
        public static Boolean ThreePointMoveBinding(Board tryBoard, Board currentBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            //move binding
            if (LinkHelper.GetPreviousMoveGroup(currentBoard, tryBoard).Count < 2) return false;
            //check diagonals
            List<Point> s = LinkHelper.GetDiagonalsAtStoneNeighbours(tryBoard, move, c);
            if (s.Count != 2) return true;
            Point q = LinkHelper.PointsBetweenDiagonals(s[0], s[1]).First(n => !n.Equals(move));
            if (tryBoard[q] != Content.Empty) return true;
            //return first point
            if (KillerFormationHelper.IsFirstPoint(tryBoard, move, q))
                return true;
            //check covered eye
            if (EyeHelper.FindCoveredEye(currentBoard, q, c))
            {
                (Boolean connectAndDie, Board b) = ImmovableHelper.ConnectAndDieMove(currentBoard, q, c, false);
                if (connectAndDie && b.MoveGroup.Liberties.Any(n => EyeHelper.IsCovered(b, n, c)))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Bent three suicide at covered eye.
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WuQingYuan_Q31453" />
        /// </summary>
        public static Boolean BentThreeSuicideAtCoveredEye(Board tryBoard, Board captureBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            if (tryBoard.MoveGroupLiberties != 1) return false;
            //bent three formation
            if (captureBoard.MoveGroupLiberties == 1 && BentThreeFormation(tryBoard, tryBoard.MoveGroup.Points))
            {
                (_, Board b) = ImmovableHelper.ConnectAndDie(captureBoard);
                if (b == null) return false;
                //get other end of move group
                IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, tryBoard.MoveGroup.Points);
                List<Point> endPoints = pointIntersect.Where(p => p.intersectCount == 1).Select(p => (Point)p.point).ToList();
                //check for covered eye
                if (endPoints.Any(p => !p.Equals(move) && WallHelper.NoEyeForSurvival(b, p, c.Opposite())))
                    return true;
            }
            return false;
        }
        #endregion

        #region kill formation patterns

        /*
 15 . . . . . . . . . . . . . . . . . . .
 16 . . . . . . . . . . . . . . . . . . . 
 17 . . . . . X X X . . . . . . . . . . . 
 18 . . . . . . . . . . . . . . . . . . . 
         */
        /// <summary>
        /// Straight three formation.
        /// </summary>
        public static Boolean StraightThreeFormation(Board tryBoard, IEnumerable<Point> contentPoints)
        {
            if (contentPoints.Count() != 3) return false;
            (int xLength, int yLength) = WithinGrid(contentPoints);
            return (xLength == 0 || yLength == 0);
        }

        /*
 15 . . . . . . . . . . . . . . . . . . .
 16 . . . . . . X . . . . . . . . . . . . 
 17 . . . . . . X X . . . . . . . . . . . 
 18 . . . . . . . . . . . . . . . . . . . 
         */
        /// <summary>
        /// Bent three formation.
        /// </summary>
        public static Boolean BentThreeFormation(Board tryBoard, IEnumerable<Point> contentPoints)
        {
            if (contentPoints.Count() != 3) return false;
            (int xLength, int yLength) = WithinGrid(contentPoints);
            return (xLength == 1 && yLength == 1);
        }

        /*
    15 . . . . . . . . . . . . . . . . . . .
    16 . . . . . . X . . . . . . . . . . . . 
    17 . . . . . X X X . . . . . . . . . . . 
    18 . . . . . . . . . . . . . . . . . . . 
        */
        /// <summary>
        /// One by three formation.
        /// </summary>
        public static Boolean OneByThreeFormation(Board tryBoard, Group moveGroup)
        {
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 4) return false;
            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            return pointIntersect.Any(p => p.intersectCount == 3);
        }

        /*
 15 . . . . . . . . . . . . . . . . . . .
 16 . . . . . X X . . . . . . . . . . . . 
 17 . . . . . . X X . . . . . . . . . . . 
 18 . . . . . . . . . . . . . . . . . . . 
         */
        /// <summary>
        /// Two by two suicidal formation.
        /// </summary>
        public static Boolean TwoByTwoSuicidalFormation(Board tryBoard, Group moveGroup)
        {
            Content c = moveGroup.Content;
            if (!TwoByTwoFormation(tryBoard, moveGroup.Points)) return false;
            //check for atari after capture
            Board captureBoard = ImmovableHelper.CaptureSuicideGroup(tryBoard, moveGroup);
            if (captureBoard == null) return false;
            foreach (Point p in moveGroup.Points)
            {
                (Boolean isSuicidal, Board b) = ImmovableHelper.IsSuicidalMove(p, c, captureBoard);
                if (isSuicidal) continue;
                if (b != null && b.AtariTargets.Any(t => t.Points.Count > 1))
                    return true;
            }
            //check end point covered
            if (CheckAnyEndPointCovered(tryBoard, moveGroup))
                return true;
            return false;
        }

        /// <summary>
        /// Two by two formation.
        /// </summary>
        private static Boolean TwoByTwoFormation(Board tryBoard, IEnumerable<Point> contentPoints)
        {
            if (contentPoints.Count() != 4) return false;
            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            if (pointIntersect.Count(p => p.intersectCount == 2) == 2)
            {
                if (contentPoints.GroupBy(p => p.x).Count(gr => gr.Count() == 2) == 2 || contentPoints.GroupBy(p => p.y).Count(gr => gr.Count() == 2) == 2)
                    return true;
            }
            return false;
        }


        /*
 15 . . . . . . . . . . . . . . . . . . .
 16 . . . . . X X . . . . . . . . . . . . 
 17 . . . . . X X . . . . . . . . . . . . 
 18 . . . . . . . . . . . . . . . . . . . 
         */
        /// <summary>
        /// Box formation.
        /// </summary>
        public static Boolean BoxFormation(Board tryBoard, Group moveGroup)
        {
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 4) return false;
            (int xLength, int yLength) = WithinGrid(contentPoints);
            return (xLength <= 1 && yLength <= 1);
        }


        /*
 15 . . . . . . . . . . . . . . . . . . .
 16 . . . . . X X X . . . . . . . . . . . 
 17 . . . . . X . . . . . . . . . . . . . 
 18 . . . . . . . . . . . . . . . . . . . 
         */
        /// <summary>
        /// Crowbar formation.
        /// </summary>
        private static Boolean CrowbarFormation(Board tryBoard, Group moveGroup)
        {
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 4) return false;
            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            if (pointIntersect.Count(p => p.intersectCount == 2) == 2)
            {
                if (contentPoints.GroupBy(p => p.x).Count(gr => gr.Count() == 3) == 1 || contentPoints.GroupBy(p => p.y).Count(gr => gr.Count() == 3) == 1)
                    return true;
            }
            return false;
        }

        /*
 15 . . . . . . . . . . . . . . . . . . .
 16 . . . . . . . . . . . . . . . . . . . 
 17 . . . . . X . . . . . . . . . . . . . 
 18 . . . . . X X X . . . . . . . . . . . 
         */
        /// <summary>
        /// Crowbar edge formation.
        /// </summary>
        public static Boolean CrowbarEdgeFormation(Board tryBoard, Group moveGroup)
        {
            if (!CrowbarFormation(tryBoard, moveGroup)) return false;
            if (!LinkHelper.GetDiagonalGroups(tryBoard).Any()) return false;
            //check end point covered
            if (CheckAnyEndPointCovered(tryBoard, moveGroup))
                return true;
            //edge formation
            if (moveGroup.Points.Count(p => !tryBoard.PointWithinMiddleArea(p)) == 3)
                return true;
            return false;
        }

        /*
 15 . . . . . . . . . . . . . . . . . . .
 16 . . . . . . . . . . . . . . . . . . . 
 17 . . . . X X X X . . . . . . . . . . . 
 18 . . . . . . . . . . . . . . . . . . . 
         */
        /// <summary>
        /// Straight four formation.
        /// </summary>
        public static Boolean StraightFourFormation(Board tryBoard, Group moveGroup)
        {
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 4) return false;
            (int xLength, int yLength) = WithinGrid(contentPoints);
            if ((xLength == 0 || yLength == 0))
                return CheckAnyEndPointCovered(tryBoard, moveGroup);
            return false;
        }

        /*
 15 . . . . . . . . . . . . . . . X . . .
 16 . . . . . X X X . . . . . . X X X . . 
 17 . . . . . X X . . . . . . . . X . . . 
 18 . . . . . . . . . . . . . . . . . . . 
         */
        /// <summary>
        /// Knife five formation.
        /// </summary>
        public static Boolean KnifeFiveFormation(Board tryBoard, Group moveGroup)
        {
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 5) return false;
            //knife five formation
            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            if (WithinThreeByTwoGrid(moveGroup))
            {
                if (pointIntersect.Count(p => p.intersectCount == 3) == 1)
                    return true;
            }
            //star formation
            if (pointIntersect.Count(p => p.intersectCount == 4) == 1)
                return true;
            return false;
        }

        /*
    15 . . . . . . . . . . . . . . . . . X .
    16 . . . . X . . . . . . . X . . . X X . 
    17 . . . X X . . . . . . . X . . . . X . 
    18 . . . . X X . . . . . X X X . . . X . 
            */
        /// <summary>
        /// Bent five formation.
        /// </summary>
        public static Boolean BentFiveFormation(Board tryBoard, Group moveGroup)
        {
            //includes T formation, one-by-four formation
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 5) return false;

            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            List<Point> middlePoint = pointIntersect.Where(p => p.intersectCount >= 3).Select(p => (Point)p.point).ToList();
            if (middlePoint.Count != 1) return false;
            if (CheckAnyEndPointCovered(tryBoard, moveGroup))
                return true;
            return false;
        }

        /*
    15 . . . . . . . . . . . . . . . . . . .
    16 . . . . . . . . X . . . . . X . X . . 
    17 X X X . . . . . X . . . . . X X X . . 
    18 . . X X . . . . X X X . . . . . . . . 
            */
        /// <summary>
        /// Crowbar five formation.
        /// </summary>
        public static Boolean CrowbarFiveFormation(Board tryBoard, Group moveGroup)
        {
            //includes three-by-two side formation
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 5) return false;

            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            if (pointIntersect.Count(p => p.intersectCount == 2) == 3 && pointIntersect.Count(p => p.intersectCount == 1) == 2)
            {
                if (CheckAnyEndPointCovered(tryBoard, moveGroup))
                    return true;
            }
            return false;
        }

        /*
 15 . . . . . . X . . . . . . X . . . . .
 16 . . . . . X X X . . . . X X X X . . . 
 17 . . . . . X X . . . . . . X . . . . . 
 18 . . . . . . . . . . . . . . . . . . . 
         */
        /// <summary>
        /// Flower six formation.
        /// </summary>
        public static Boolean FlowerSixFormation(Board tryBoard, Group moveGroup)
        {
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 6) return false;
            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            if (pointIntersect.Count(p => p.intersectCount == 4) == 1)
            {
                if (pointIntersect.Count(p => p.intersectCount == 2) == 3)
                    return true;
                else if (CheckAnyEndPointCovered(tryBoard, moveGroup))
                    return true;
            }
            return false;
        }

        /*
    15 . . . . . . . . . . . . . . . . . . .
    16 . . . . X . . . . . . . . . . . . . . 
    17 . . . X X . . . . X X . . X X . . . . 
    18 . . . X X X . . X X X X . X X X X . . 

    15 . . . . X . . . . . . . . . . . . . .
    16 . . . . X X X X . . . . . . . . . . . 
    17 . . . . X . . . . . . . . . . . . . . 
    18 . . . . . . . . . . . . . . . . . . . 
            */
        /// <summary>
        /// Knife six formation.
        /// </summary>
        public static Boolean KnifeSixFormation(Board tryBoard, Group moveGroup)
        {
            //includes two-by-four formation
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 6) return false;
            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            if (pointIntersect.Count(p => p.intersectCount == 3) >= 1)
            {
                if (CheckAnyEndPointCovered(tryBoard, moveGroup))
                    return true;
            }
            return false;
        }

        /*
 14 X . . . . . . . . . . . . . . . . . .
 15 X X X . . . . . . . . . . . . . . . .
 16 X X . . . . . . . . . . . . . . . . . 
 17 X . . . . . . . X X X . . . . X X . . 
 18 . . . . . . . . X X X X . . X X X X X 
         */
        /// <summary>
        /// Odd seven formation.
        /// </summary>
        public static Boolean OddSevenFormation(Board tryBoard, Group moveGroup)
        {
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 7) return false;

            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            List<dynamic> intersectPoints = pointIntersect.Where(p => p.intersectCount == 3).ToList();
            if (intersectPoints.Count == 2 && !tryBoard.GetStoneAndDiagonalNeighbours(intersectPoints[0].point).Contains(intersectPoints[1].point))
                return false;
            if (intersectPoints.Count >= 1)
            {
                if (CheckAnyEndPointCovered(tryBoard, moveGroup))
                    return true;
            }
            return false;
        }

        /*
 14 . X . . . . . . . . . X . . . X X . .
 15 X X X . . . . . . . X X X . . X X X .
 16 X X . . . . . . . . X X . . . . X . . 
 17 X . . . . . . . . . . X . . . . X . . 
 18 . . . . . . . . . . . . . . . . . . . 
        
15 . . . . . . . . . . . . . x . . . . .
16 x x . . . . . . . . . . x x x x x . . 
17 x x x . . . . . . . . . . x . . . . . 
18 . x x . . . . . . . . . . . . . . . . 
         */
        /// <summary>
        /// Flower seven formation.
        /// </summary>
        public static Boolean FlowerSevenFormation(Board tryBoard, Group moveGroup)
        {
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 7) return false;
            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            if (pointIntersect.Count(p => p.intersectCount == 4) == 1)
            {
                if (pointIntersect.Count(p => p.intersectCount == 2) == 6)
                    return true;
                else if (CheckAnyEndPointCovered(tryBoard, moveGroup))
                    return true;
            }
            return false;
        }


        /// <summary>
        /// Check any end point covered. 
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WuQingYuan_Q31682" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31682_2" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31682_x" />
        /// Two liberties <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_WuQingYuan_Q31471" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_Corner_A132" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_20230121_8" />
        /// <see cref="UnitTestProject.DailyGoProblems.DailyGoProblems_20250920_6" />
        /// </summary>
        private static Boolean CheckAnyEndPointCovered(Board tryBoard, Group moveGroup)
        {
            if (moveGroup.Liberties.Count > 2) return false;
            IEnumerable<dynamic> endPoints = GetPointIntersect(tryBoard, moveGroup.Points).Where(p => p.intersectCount == 1);
            return endPoints.Any(q => EndPointCovered((Point)q.point, tryBoard, moveGroup));
        }

        /// <summary>
        /// End point covered. 
        /// </summary>
        private static Boolean EndPointCovered(Point endPoint, Board tryBoard, Group moveGroup)
        {
            Content c = moveGroup.Content;
            List<Point> diagonals = LinkHelper.GetDiagonalPoints(tryBoard, endPoint);
            if (diagonals.Count == 0) return false;
            if (moveGroup.Liberties.Count == 2)
            {
                if (diagonals.Any(d => tryBoard[d] == c.Opposite())) return false;
                if (!ImmovableHelper.CheckConnectAndDie(tryBoard, moveGroup)) return false;
                //check last move to connect or end point
                if (tryBoard.Move != null && !tryBoard.IsPassMove)
                {
                    if (tryBoard.GetStoneNeighbours().Count(n => tryBoard[n] == c) == 1 && !tryBoard.Move.Equals(endPoint))
                        return false;
                }
                return true;
            }
            else if (moveGroup.Liberties.Count == 1)
            {
                if (diagonals.Any(d => tryBoard[d] != c)) return false;
                //check last move to connect or end point
                if (tryBoard.Move != null && !tryBoard.IsPassMove)
                {
                    if (tryBoard.GetStoneNeighbours().Count(n => tryBoard[n] == c) == 1 && !tryBoard.Move.Equals(endPoint) && !tryBoard.GetMoveLiberties().Any())
                        return false;
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// Get point intersect.
        /// </summary>
        public static IEnumerable<dynamic> GetPointIntersect(Board tryBoard, IEnumerable<Point> contentPoints)
        {
            return contentPoints.Select(p => new { point = p, intersectCount = tryBoard.GetStoneNeighbours(p).Intersect(contentPoints).Count() });
        }

        /// <summary>
        /// Killer group within 3 by 2 grid.
        /// </summary>
        public static Boolean WithinThreeByTwoGrid(Group moveGroup)
        {
            (int xLength, int yLength) = WithinGrid(moveGroup.Points);
            return ((xLength <= 2 && yLength <= 1) || (xLength <= 1 && yLength <= 2));
        }

        /// <summary>
        /// Within grid, or rectangular space defining the max and min of points in x-axis and y-axis.
        /// </summary>
        public static (int, int) WithinGrid(IEnumerable<Point> points)
        {
            int xLength = points.Max(p => p.x) - points.Min(p => p.x);
            int yLength = points.Max(p => p.y) - points.Min(p => p.y);
            return (xLength, yLength);
        }

        /// <summary>
        /// Grid dimension changed.
        /// </summary>
        public static Boolean GridDimensionChanged(IEnumerable<Point> pointsA, IEnumerable<Point> pointsB)
        {
            (int xLengthA, int yLengthA) = WithinGrid(pointsA);
            (int xLengthB, int yLengthB) = WithinGrid(pointsB);
            return (xLengthA != xLengthB || yLengthA != yLengthB);
        }

        /// <summary>
        /// Max length of x and y length of grid.
        /// </summary>
        public static int MaxLengthOfGrid(IEnumerable<Point> points)
        {
            (int xLength, int yLength) = WithinGrid(points);
            int maxLength = Math.Max(xLength, yLength);
            return maxLength;
        }
        #endregion

        #region exclusive killer formation patterns

        /*
    15 . . . . . . . . . . . . . . . . . . .
    16 . . . . . . . . . . . . . . . . . . . 
    17 X . . . . . . . . . . . . . . . . . . 
    18 X X . . . . . . . . . . . . . . . . . 
        */
        /// <summary>
        /// Corner three formation.
        /// </summary>
        public static Boolean CornerThreeFormation(Board tryBoard, Group moveGroup = null)
        {
            if (moveGroup == null) moveGroup = tryBoard.MoveGroup;
            else moveGroup = tryBoard.GetCurrentGroup(moveGroup);
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 3 || tryBoard.MoveGroupLiberties != 1) return false;
            if (!contentPoints.Any(p => tryBoard.CornerPoint(p)) || contentPoints.Any(p => tryBoard.PointWithinMiddleArea(p))) return false;
            if (MaxLengthOfGrid(moveGroup.Points) != 1) return false;
            if (!LinkHelper.GetDiagonalGroups(tryBoard).Any()) return false;
            if (tryBoard.AtariTargets.Count == 0) return false;
            return true;
        }


        /// <summary>
        /// Possible corner three formation. 
        /// <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario_Corner_A139_2" />
        /// </summary>
        public static Boolean PossibleCornerThreeFormation(Board currentBoard, Point p, Content c)
        {
            Point corner = currentBoard.GetStoneNeighbours(p).FirstOrDefault(n => currentBoard.CornerPoint(n));
            if (corner.IsEmpty() || currentBoard[corner] != Content.Empty) return false;
            if (currentBoard.GetStoneNeighbours(corner).Any(n => currentBoard[n] != Content.Empty)) return false;
            List<Point> diagonals = ImmovableHelper.GetDiagonalsOfTigerMouth(currentBoard, p, c);
            if (diagonals.Any(n => currentBoard.PointWithinMiddleArea(n) && EyeHelper.FindRealEyeWithinEmptySpace(currentBoard, n, c)))
            {
                IEnumerable<Board> moveBoards = GameHelper.GetMoveBoards(currentBoard, currentBoard.GetStoneNeighbours(corner), c.Opposite());
                if (moveBoards.Any(b => !ImmovableHelper.CheckConnectAndDie(b, b.MoveGroup, false)))
                    return true;
            }
            return false;
        }

        /*
    15 . . . . . . . . . . . . . . . . . . .
    16 X . . . . . . . . . . . . . . . . . . 
    17 X X . . . . . . . . . . . . . . . . . 
    18 X X X . . . . . . . . . . . . . . . . 
        */
        /// <summary>
        /// Corner six formation.
        /// </summary>
        public static Boolean CornerSixFormation(Board tryBoard, Group moveGroup = null)
        {
            if (moveGroup == null) moveGroup = tryBoard.MoveGroup;
            else moveGroup = tryBoard.GetCurrentGroup(moveGroup);
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 6) return false;
            if (!contentPoints.Any(p => tryBoard.CornerPoint(p)) || contentPoints.Where(p => tryBoard.PointWithinMiddleArea(p)).Count() != 1) return false;
            IEnumerable<dynamic> pointIntersect = GetPointIntersect(tryBoard, contentPoints);
            if (pointIntersect.Count(p => p.intersectCount == 3) != 2) return false;
            if (MaxLengthOfGrid(moveGroup.Points) != 2) return false;
            if (!LinkHelper.GetDiagonalGroups(tryBoard).Any()) return false;
            return true;
        }

        /*
    15 . . . . . . . . . . . . . . . . . . .
    16 X . . . . . . . . . . . . . . . . . . 
    17 X . . . . . . . . . . . . . . . . . . 
    18 X X . . . . . . . . . . . . . . . . . 
        */
        /// <summary>
        /// Bent four corner formation.
        /// </summary>
        public static Boolean BentFourCornerFormation(Board tryBoard, Group moveGroup = null)
        {
            if (moveGroup == null) moveGroup = tryBoard.MoveGroup;
            else moveGroup = tryBoard.GetCurrentGroup(moveGroup);
            HashSet<Point> contentPoints = moveGroup.Points;
            if (contentPoints.Count() != 4) return false;
            if (!contentPoints.Any(p => tryBoard.CornerPoint(p)) || contentPoints.Any(p => tryBoard.PointWithinMiddleArea(p))) return false;
            if (MaxLengthOfGrid(moveGroup.Points) != 2) return false;

            if (tryBoard.GetNeighbourGroups(moveGroup).Count != 1) return false;
            return true;
        }

        /*
    15 . . . . . . . . . . . . . . . . . . .
    16 . . . . X X X . . . . . . . . . . . . 
    17 . . . . X X X . . . . . . . . . . . . 
    18 . . . . . . . . . . . . . . . . . . . 
            */
        /// <summary>
        /// Rectangle six formation.
        /// </summary>
        public static Boolean RectangleSixFormation(Board tryBoard, Group moveGroup)
        {
            if (tryBoard.Move == null || tryBoard.IsPassMove) return false;
            if (!moveGroup.Equals(tryBoard.MoveGroup)) return false;
            if (!KillerFormationHelper.SuicideMoveValidWithOneEmptySpaceLeft(tryBoard)) return false;
            if (!LinkHelper.FindDiagonalCut(tryBoard).Any()) return false;
            HashSet<Point> contentPoints = tryBoard.MoveGroup.Points;
            if (contentPoints.Count() != 6) return false;
            (int xLength, int yLength) = WithinGrid(contentPoints);
            return (xLength == 2 && yLength == 1) || (xLength == 1 && yLength == 2);
        }

        #endregion

        #region miscellaneous kill formation functions
        /// <summary>
        /// Opponent break kill formation.
        /// <see cref="UnitTestProject.SpecificNeutralMoveTest.SpecificNeutralMoveTest_Scenario_TianLongTu_Q16827" />
        /// <see cref="UnitTestProject.KillerFormationTest.KillerFormationTest_Scenario_TianLongTu_Q16859_2" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_TianLongTu_Q2413_2" /> 
        /// Check group next to corner <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_A2Q28_101Weiqi" /> 
        /// </summary>
        public static Boolean OpponentBreakKillFormation(Board tryBoard, Board currentBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            List<Group> groups = tryBoard.GetGroupsFromStoneNeighbours();
            if (groups.Count != 1 || groups.First().Points.Count < 4) return false;
            Group targetGroup = groups.First();
            if (LinkHelper.GetDiagonalGroups(tryBoard, targetGroup).Any()) return false;
            //check kill formation
            if (KillerFormationHelper.TryKillFormation(currentBoard, c.Opposite(), new List<Point>() { move }).Item1)
                return true;
            return false;
        }

        /// <summary>
        /// Corner kill formation.
        /// </summary>
        public static Boolean CornerKillFormation(Board tryBoard, Point? p = null, Content c = Content.Unknown)
        {
            if (p == null) p = tryBoard.Move.Value;
            if (c == Content.Unknown) c = tryBoard.GetGroupAt(p.Value).Content;
            if (!tryBoard.CornerPoint(p)) return false;
            if (tryBoard.GetClosestPoints(p.Value, c.Opposite()).Count >= 3 && !tryBoard.GetClosestPoints(p.Value, c).Any())
                return true;
            return false;
        }

        /// <summary>
        /// Tiger mouth at diagonal.
        /// </summary>
        public static List<Group> TigerMouthAtDiagonal(Board tryBoard)
        {
            Content c = tryBoard.MoveGroup.Content;
            if (tryBoard.MoveGroup.Points.Count != 1 || tryBoard.MoveGroupLiberties != 1) return null;
            Point liberty = tryBoard.MoveGroup.Liberties.First();
            List<Point> points = LinkHelper.GetMoveDiagonals(tryBoard).Where(n => tryBoard.GetStoneNeighbours(n).Contains(liberty)).ToList();
            return tryBoard.GetGroupsFromPoints(points).Where(n => n.Liberties.Count > 1).ToList();
        }

        /// <summary>
        /// First point in killer group.
        /// </summary>
        public static Point FirstPointInKillerGroup(Board board, Group killerGroup, Boolean checkSuicidal = false)
        {
            Point p;
            Content c = killerGroup.Content;
            if (!checkSuicidal)
                p = killerGroup.Points.FirstOrDefault(n => board[n] == Content.Empty);
            else
            {
                IEnumerable<Point> points = killerGroup.Points.Where(n => board[n] == Content.Empty && !ImmovableHelper.IsSuicidalMove(board, n, c.Opposite()));
                p = points.OrderByDescending(n => board.OpponentAtStoneNeighbour(n, c.Opposite()).Any()).FirstOrDefault();
            }
            return p;
        }

        /// <summary>
        /// Check box formation suicidal move.
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_A151_101Weiqi_7" />
        /// </summary>
        public static (Boolean, Point?) CheckBoxFormationSuicidalMove(Board tryBoard, Board currentBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            Group killerGroup = GroupHelper.GetDirectKillerGroup(currentBoard, move, c.Opposite());
            if (killerGroup != null && KillerFormationHelper.BoxFormation(tryBoard, killerGroup))
            {
                List<Group> ngroups = tryBoard.GetNeighbourGroups(killerGroup);
                if (ngroups.Count != 1) return (false, null);
                Point p = killerGroup.Points.First();
                if (!p.Equals(move))
                    return (true, null);
                if (ngroups.First().Liberties.Except(killerGroup.Points).Any())
                    return (true, null);
                return (false, p);
            }
            return (false, null);
        }
        #endregion
    }
}
