using System;
using System.Collections.Generic;
using System.Linq;

namespace Go
{
    public class ImmovableHelper
    {
        #region tiger mouth
        /// <summary>
        /// Find tiger mouth.
        /// </summary>
        public static Point? FindTigerMouth(Board board, Point p, Content c)
        {
            Content content = board[p];
            List<Point> nstones = board.GetStoneNeighbours(p);
            if (nstones.Count(n => board[n] == c) != nstones.Count - 1) return null;
            if (board.OneLibertyNeighbourGroup(p, c.Opposite()).Any()) return null;
            if (content == Content.Empty)
            {
                Point q = nstones.First(n => board[n] != c);
                if (board[q] == Content.Empty || board.GetGroupAt(q).Liberties.Count == 2)
                    return q;
            }
            else if (content == c.Opposite())
            {
                Group group = board.GetGroupAt(p);
                if (group.Liberties.Count == 1)
                    return group.Liberties.First();
            }
            return null;
        }

        /// <summary>
        /// Find empty tiger mouth.
        /// </summary>
        public static Boolean FindEmptyTigerMouth(Board board, Point p, Content c)
        {
            return (board[p] == Content.Empty && FindTigerMouth(board, p, c) != null);
        }

        /// <summary>
        /// Find empty tiger mouth at move.
        /// </summary>
        public static IEnumerable<Point> FindEmptyTigerMouthAtMove(Board board, Point? p = null)
        {
            if (p == null) p = board.Move.Value;
            Content c = board[p.Value];
            return board.GetStoneNeighbours(p.Value).Where(n => FindEmptyTigerMouth(board, n, c));
        }

        /// <summary>
        /// Find tiger mouth for link.
        /// </summary>
        public static Boolean FindTigerMouthForLink(Board board, Point p, Content c)
        {
            if (!ImmovableHelper.FindEmptyTigerMouth(board, p, c)) return false;
            List<Group> groups = board.GetGroupsFromStoneNeighbours(p, c.Opposite());
            if (WallHelper.TargetAttackWithKillableGroup(board, groups))
                return true;
            return false;
        }

        /// <summary>
        /// Get diagonals of tiger mouth.
        /// </summary>
        public static List<Point> GetDiagonalsOfTigerMouth(Board board, Point p, Content c, Boolean checkContent = true)
        {
            List<Point> npoints = LinkHelper.GetDiagonalsAtStoneNeighbours(board, p, c);
            List<Point> diagonals = board.GetDiagonalNeighbours(p).Where(n => (!checkContent || board[n] != c) && board.GetStoneNeighbours(n).Intersect(npoints).Count() >= 2).ToList();
            return diagonals;
        }
        #endregion

        #region immovable point
        /// <summary>
        /// Is immovable point. Check for links and semi solid eye. 
        /// Empty point <see cref="UnitTestProject.SurvivalTigerMouthMoveTest.SurvivalTigerMouthMoveTest_Scenario_GuanZiPu_A3" />
        /// Check connect and die <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario_Corner_A28" />
        /// Check filled point connect and die <see cref="UnitTestProject.NeutralPointMoveTest.NeutralPointMoveTest_Scenario_TianLongTu_Q16975" />
        /// <see cref="UnitTestProject.CoveredEyeMoveTest.CoveredEyeMoveTest_Scenario_XuanXuanGo_Q18341" />
        /// <see cref="UnitTestProject.ThreeLibertySuicidalTest.ThreeLibertySuicidalTest_Scenario_TianLongTu_Q14992_2" />
        /// Check for ko possibility <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario_WuQingYuan_Q30986" />
        /// </summary>
        public static Boolean IsImmovablePoint(Board board, Point p, Content c)
        {
            if (board[p] == Content.Empty)
            {
                if (PrecheckNotSuicidal(board, p, c.Opposite()))
                    return false;
                (Boolean suicidal, Board b) = ImmovableHelper.IsSuicidalMove(p, c.Opposite(), board, true);
                if (!suicidal)
                    return false;
                if (b == null)
                    return WallHelper.StrongNeighbourGroups(board, p, c.Opposite());
                if (IsConfirmTigerMouth(board, b) != null)
                    return true;
            }
            else if (board[p] == c.Opposite())
            {
                Group targetGroup = board.GetGroupAt(p);
                if (!UnescapableGroup(board, targetGroup).Item1)
                    return false;
                if (!WallHelper.StrongNeighbourGroups(board, targetGroup))
                    return false;
                if (CheckForKoInImmovablePoint(board, targetGroup))
                    return false;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Is immovable point at move diagonal.
        /// </summary>
        public static IEnumerable<Point> IsImmovablePointAtMoveDiagonal(Board board, Point p, Content c)
        {
            return board.GetDiagonalNeighbours(p).Where(n => ImmovableHelper.IsImmovablePoint(board, n, c));
        }

        /// <summary>
        /// Check for ko in immovable point.
        /// Check capture neighbour groups <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario_WuQingYuan_Q30986" />
        /// <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario_WindAndTime_Q29998_2" />
        /// <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario_TianLongTu_Q16446" />
        /// Check for reverse ko fight <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario_WindAndTime_Q29998" />
        /// </summary>
        private static Boolean CheckForKoInImmovablePoint(Board board, Group targetGroup)
        {
            if (targetGroup.Points.Count != 1 || targetGroup.Liberties.Count != 1) return false;
            Content c = targetGroup.Content;
            Point liberty = targetGroup.Liberties.First();

            if (KoHelper.IsKoFight(board, targetGroup))
                return true;
            //check capture neighbour groups
            List<Group> ngroups = board.OneLibertyNeighbourGroup(liberty, c.Opposite());
            if (ngroups.Count > 1)
            {
                foreach (Group group in ngroups)
                {
                    (Boolean unEscapable, Board b) = ImmovableHelper.UnescapableGroup(board, group);
                    if (!unEscapable && KoHelper.IsKoFight(b, targetGroup))
                        return true;
                }
            }

            //check for reverse ko fight 
            if (KoHelper.MakeKoFightFromEyePoint(board, liberty, c).Item1)
                return true;
            return false;
        }

        /// <summary>
        /// Is confirm tiger mouth.
        /// Check connect and die on current board <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_TianLongTu_Q16827" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_A17_2" />
        /// Check connect and die on captured board <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_XuanXuanGo_B32" />
        /// <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario1dan21" />
        /// </summary>.
        public static Board IsConfirmTigerMouth(Board currentBoard, Board tryBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;

            Point? p = FindTigerMouth(currentBoard, move, c.Opposite());
            if (p == null) return null;

            Board capturedBoard = CaptureSuicideGroup(move, tryBoard);
            if (capturedBoard == null) return null;

            if (!WallHelper.StrongNeighbourGroups(currentBoard, move, c))
                return null;
            if (!WallHelper.StrongNeighbourGroups(capturedBoard, move, c))
                return null;
            if (SuicidalAfterMustHaveMove(currentBoard, tryBoard))
                return null;
            return capturedBoard;
        }

        /// <summary>
        /// Suicide move after must have move.
        /// <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario_XuanXuanGo_Q18500" />
        /// <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario1dan21" />
        /// </summary>
        public static Boolean SuicidalAfterMustHaveMove(Board currentBoard, Board tryBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            Point eyePoint = currentBoard.GetDiagonalNeighbours(move).FirstOrDefault(n => EyeHelper.FindCoveredEye(currentBoard, n, c.Opposite()));
            if (eyePoint.IsEmpty()) return false;
            if (!LinkHelper.GetPreviousMoveGroup(currentBoard, tryBoard).All(n => n.Liberties.Count <= 2)) return false;

            (Point p, Group threatGroup) = LinkHelper.GetLibertyPointFromThreatGroup(currentBoard, move, c.Opposite());
            (Boolean suicidal, Board b) = ImmovableHelper.IsSuicidalMove(p, c, currentBoard);
            if (suicidal) return false;

            if (ImmovableHelper.IsSuicidalMove(b, move, c.Opposite()))
                return true;
            return false;
        }
        #endregion

        #region three liberty connect and die
        /// <summary>
        /// Three liberty connect and die. Only for covered tiger mouth.
        /// <see cref="UnitTestProject.ThreeLibertySuicidalTest.ThreeLibertySuicidalTest_Scenario_TianLongTu_Q14992" />
        /// <see cref="UnitTestProject.ThreeLibertySuicidalTest.ThreeLibertySuicidalTest_Scenario_TianLongTu_Q14992_2" />
        /// </summary>
        public static (Boolean, Board) ThreeLibertyConnectAndDie(Board board, Group targetGroup = null, Boolean koEnabled = true)
        {
            if (targetGroup == null) targetGroup = board.MoveGroup;
            else targetGroup = board.GetCurrentGroup(targetGroup);
            if (targetGroup.Liberties.Count != 3) return (false, null);
            Content c = targetGroup.Content;
            //find covered tiger mouth
            List<Point> liberties = targetGroup.Liberties.Where(n => ImmovableHelper.FindEmptyTigerMouth(board, n, c) && EyeHelper.IsCovered(board, n, c)).ToList();
            foreach (Point p in liberties)
            {
                Board b = board.MakeMoveOnNewBoard(p, c.Opposite(), false);
                if (b == null || b.MoveGroupLiberties != 1) continue;

                Point q = b.MoveGroup.Liberties.First();
                (Boolean connectAndDie, Board b2) = ImmovableHelper.ConnectAndDieMove(b, q, c, !koEnabled);
                if (connectAndDie && b2.MoveGroupLiberties == 2 && EyeHelper.FindCoveredEye(b2, p, c))
                    return (true, b2);
            }
            return (false, null);
        }

        /// <summary>
        /// Two and three liberties connect and die.
        /// </summary>
        public static Boolean TwoAndThreeLibertiesConnectAndDie(Board board, Group targetGroup = null, Boolean koEnabled = true)
        {
            if (ImmovableHelper.CheckConnectAndDie(board, targetGroup, koEnabled)) return true;
            if (ImmovableHelper.ThreeLibertyConnectAndDie(board, targetGroup, koEnabled).Item1) return true;
            return false;
        }
        #endregion

        #region suicidal move
        /// <summary>
        /// Precheck not suicidal.
        /// </summary>
        public static Boolean PrecheckNotSuicidal(Board board, Point p, Content c)
        {
            List<Point> liberties = board.GetMoveLiberties(p);
            List<Group> groups = board.GetGroupsFromStoneNeighbours(p, c.Opposite());
            if (board.GetLibertiesOfGroups(groups).Union(liberties).Count() - (groups.Any() ? 1 : 0) >= 2)
                return true;
            return false;
        }

        /// <summary>
        /// Is suicidal move.
        /// </summary>
        public static Boolean IsSuicidalMove(Board board, Point p, Content c, Boolean overrideKo = false)
        {
            if (PrecheckNotSuicidal(board, p, c))
                return false;
            return IsSuicidalMove(p, c, board, overrideKo).Item1;
        }

        /// <summary>
        /// Is suicidal move.
        /// <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_Corner_A80" />
        /// <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_Corner_A80_2" />
        /// <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_WuQingYuan_Q31503" />
        /// </summary>
        public static (Boolean, Board) IsSuicidalMove(Point p, Content c, Board board, Boolean overrideKo = false)
        {
            Board b = board.MakeMoveOnNewBoard(p, c, overrideKo);
            if (b == null) return (true, null);
            if (b.MoveGroupLiberties != 1) return (false, b);
            if (KoHelper.IsKoFight(b))
            {
                if (overrideKo) return (false, b);
                return (true, null);
            }
            return (true, b);
        }

        /// <summary>
        /// Is suicidal without ko.
        /// </summary>
        public static Boolean IsSuicidalWithoutKo(Board board, Group group = null)
        {
            if (group == null) group = board.MoveGroup;
            else group = board.GetCurrentGroup(group);
            return group.Liberties.Count == 1 && !KoHelper.IsKoFight(board, group);
        }

        /// <summary>
        /// Is suicide move on capture.
        /// <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_Corner_B28_2" />
        /// </summary>
        public static (Boolean, Board) IsSuicidalOnCapture(Board board, Group targetGroup = null, Boolean koEnabled = false)
        {
            Board b = ImmovableHelper.CaptureSuicideGroup(board, targetGroup, koEnabled);
            if (b == null)
            {
                if (KoHelper.IsKoFight(board, targetGroup)) return (true, null);
                return (false, null);
            }
            if (b.MoveGroupLiberties != 1) return (false, b);
            if (KoHelper.IsKoFight(b))
            {
                if (koEnabled) return (false, b);
                return (true, null);
            }
            return (true, b);
        }

        /// <summary>
        /// Capture suicide group.
        /// </summary>
        public static Board CaptureSuicideGroup(Point p, Board board, Boolean overrideKo = true)
        {
            if (board[p] == Content.Empty) return null;
            return CaptureSuicideGroup(board, board.GetGroupAt(p), overrideKo);
        }

        public static Board CaptureSuicideGroup(Board board, Group group = null, Boolean overrideKo = true)
        {
            if (group == null) group = board.MoveGroup;
            else group = board.GetCurrentGroup(group);
            Content c = group.Content.Opposite();
            if (group.Liberties.Count != 1) return null;
            return board.MakeMoveOnNewBoard(group.Liberties.First(), c, overrideKo);
        }

        /// <summary>
        /// Make move at liberty.
        /// </summary>
        public static Board MakeMoveAtLiberty(Board board, Group group)
        {
            List<Point> liberties = board.GetGroupLiberties(group);
            if (liberties.Count != 1) return null;
            return board.MakeMoveOnNewBoard(liberties.First(), group.Content);
        }

        /// <summary>
        /// Check capture secure.
        /// </summary>
        public static Boolean CheckCaptureSecure(Board board, Group group, Boolean immovable = false)
        {
            Content c = group.Content;
            if (board.GetGroupLiberties(group).Count > 1) return false;
            Board escapeBoard = ImmovableHelper.MakeMoveAtLiberty(board, group);
            if (immovable)
            {
                if (escapeBoard != null) return false;
            }
            else if (escapeBoard != null && escapeBoard.MoveGroupLiberties > 1)
                return false;
            return true;
        }

        /// <summary>
        /// Is suicidal move for both players.
        /// </summary>
        public static Boolean IsSuicidalMoveForBothPlayers(Board board, Point p, Boolean connectAndDie = false)
        {
            if (EyeHelper.FindEye(board, p)) return false;
            if (!connectAndDie)
            {
                if (ImmovableHelper.IsSuicidalMove(board, p, Content.Black) && ImmovableHelper.IsSuicidalMove(board, p, Content.White))
                    return true;
            }
            else
            {
                (Boolean suicidal, Board b) = ImmovableHelper.IsSuicidalMove(p, Content.Black, board);
                (Boolean suicidal2, Board b2) = ImmovableHelper.IsSuicidalMove(p, Content.White, board);
                if ((suicidal || ImmovableHelper.CheckConnectAndDie(b)) && (suicidal2 || ImmovableHelper.CheckConnectAndDie(b2)))
                    return true;
            }
            return false;
        }
        #endregion

        #region snapback
        /// <summary>
        /// Check snapback from move.
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WindAndTime_Q30234" />
        /// <see cref="UnitTestProject.PreAtariMoveTest.PreAtariMoveTest_Scenario_Corner_A55" />
        /// Check base line move <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_TianLongTu_Q16851" /> 
        /// </summary>
        public static Boolean CheckSnapbackFromMove(Board board, Point? eyePoint = null)
        {
            if (eyePoint == null) eyePoint = board.Move.Value;
            Content c = board[eyePoint.Value];
            Group eyeGroup = board.GetGroupAt(eyePoint.Value);
            if (eyeGroup.Liberties.Count != 1) return false;

            if (board.PointWithinMiddleArea(eyePoint.Value))
            {
                //check three opponent stones
                List<Point> nstones = board.OpponentAtStoneNeighbour(eyePoint.Value, c).ToList();
                if (nstones.Count != 3) return false;
                Point middleStone = nstones.First(n => board.GetDiagonalNeighbours(n).Count(d => nstones.Contains(d)) >= 2);
                Group target = board.GetGroupAt(middleStone);
                if (CheckSnapback(board, target, eyeGroup))
                    return true;
            }
            else
            {
                //check base line move
                if (!ImmovableHelper.GetDiagonalsOfTigerMouth(board, eyePoint.Value, c.Opposite()).Any()) return false;
                if (board.GetNeighbourGroups(eyeGroup).Any(n => CheckSnapback(board, n, eyeGroup)))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Check snapback.
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_A26" />
        /// <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario_WuQingYuan_Q31493" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_B31_4" />
        /// Two point move <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_WindAndTime_Q30234" />
        /// <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_Scenario_TianLongTu_Q16924" />
        /// Escape suicide group <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario3dan17_2" />
        /// </summary>
        public static Boolean CheckSnapback(Board board, Group target, Group eyeGroup)
        {
            Content c = target.Content;
            if (target.Points.Count == 1 || target.Liberties.Count != 2) return false;
            foreach (Board b in GameHelper.GetMoveBoards(board, target.Liberties, c.Opposite()))
            {
                if (b.MoveGroup.Points.Count == 1)
                {
                    if (IsSnapback(b, eyeGroup, b.MoveGroup))
                        return true;
                }
                else
                {
                    List<Group> groups = AtariHelper.AtariByGroup(b, target).Where(n => !n.Equals(b.GetCurrentGroup(eyeGroup))).ToList();
                    if (groups.Any(n => IsSnapback(b, eyeGroup, n)))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Is snapback.
        /// </summary>
        public static Boolean IsSnapback(Board board, Group eyeGroup, Group suicideGroup)
        {
            if (suicideGroup.Points.Count != 1 || suicideGroup.Liberties.Count != 1) return false;
            if (eyeGroup.Liberties.Count != 1) return false;
            if (!board.OneLibertyNeighbourGroup(eyeGroup).Any(n => n.Points.Count > 1)) return false;
            //capture suicide group
            Board b = ImmovableHelper.CaptureSuicideGroup(board, suicideGroup);
            if (b.MoveGroup.Points.Count == 1 || b.MoveGroupLiberties != 1) return false;
            //capture eye group
            Board b2 = ImmovableHelper.CaptureSuicideGroup(board, eyeGroup);
            if (b2 == null) return false;
            if (b2.MoveGroupLiberties == 1) return true;
            //escape suicide group
            if (!ImmovableHelper.UnescapableGroup(b2, suicideGroup).Item1)
                return true;
            return false;
        }
        #endregion

        #region connect and die
        /// <summary>
        /// Check connect and die.
        /// </summary>
        public static Boolean CheckConnectAndDie(Board board, Group targetGroup = null, Boolean koEnabled = true)
        {
            return ConnectAndDie(board, targetGroup, koEnabled).Item1;
        }

        /// <summary>
        /// Precheck not connect and die move.
        /// </summary>
        public static Boolean PrecheckNotConnectAndDieMove(Board board, Point p, Content c)
        {
            List<Point> liberties = board.GetMoveLiberties(p);
            List<Group> groups = board.GetGroupsFromStoneNeighbours(p, c.Opposite());
            if (board.GetLibertiesOfGroups(groups).Union(liberties).Count() - (groups.Any() ? 1 : 0) >= 3)
                return true;
            return false;
        }

        /// <summary>
        /// Connect and die move.
        /// </summary>
        public static (Boolean, Board) ConnectAndDieMove(Board board, Point p, Content c, Boolean koEnabled = true, Boolean preCheck = true)
        {
            if (!GameHelper.SetupMoveAvailable(board, p, c)) return (false, null);
            if (preCheck && PrecheckNotConnectAndDieMove(board, p, c)) return (false, null);
            Board b = board.MakeMoveOnNewBoard(p, c, !koEnabled);
            if (b == null) return (true, b);
            if (ImmovableHelper.CheckConnectAndDie(b, b.GetGroupAt(p), koEnabled))
                return (true, b);
            return (false, b);
        }

        /// <summary>
        /// Connect and die.
        /// <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_Corner_A80" />
        /// <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_XuanXuanGo_B32" />
        /// Suicidal capture <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_B25" />
        /// <see cref="UnitTestProject.SpecificNeutralMoveTest.SpecificNeutralMoveTest_Scenario_Corner_A55" />
        /// </summary>
        public static (Boolean, Board) ConnectAndDie(Board board, Group group = null, Boolean koEnabled = true)
        {
            if (group == null) group = board.MoveGroup;
            else group = board.GetCurrentGroup(group);
            Content c = group.Content;
            if (group.Liberties.Count > 2) return (false, null);

            //make kill move
            List<dynamic> killBoards = new List<dynamic>();
            foreach (Point liberty in group.Liberties)
            {
                if (!GameHelper.SetupMoveAvailable(board, liberty, c.Opposite())) continue;
                (_, Board b) = ImmovableHelper.IsSuicidalMove(liberty, c.Opposite(), board, koEnabled);
                if (b == null) continue;
                Boolean resolveAtari = Board.ResolveAtari(board, b);
                Boolean captured = b.CapturedList.Any();
                int moveLiberties = b.GetMoveLiberties().Count;
                int moveGroupLiberties = b.MoveGroupLiberties;
                killBoards.Add(new { b, resolveAtari, captured, moveLiberties, moveGroupLiberties });
            }

            killBoards = killBoards.OrderByDescending(k => k.resolveAtari).ThenByDescending(k => k.captured).ThenByDescending(k => k.moveLiberties).ThenByDescending(k => k.moveGroupLiberties).ToList();
            foreach (dynamic k in killBoards)
            {
                Board b = k.b;
                //check if captured
                if (b.IsCapturedGroup(group))
                    return (true, b);

                //check if escapable
                if (UnescapableGroup(b, group, !koEnabled).Item1)
                    return (true, b);
            }
            return (false, null);
        }

        /// <summary>
        /// Unescapable group. Ensure target group cannot escape by moving at liberty point or capturing neighbour groups.   
        /// <see cref="UnitTestProject.PreAtariMoveTest.PreAtariMoveTest_Scenario_Corner_A85" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_Q14981" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_GuanZiPu_A12" />
        /// Check killer ko within killer group <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_XuanXuanGo_A28_101Weiqi" />
        /// Recursive connect and die <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_A44_101Weiqi" />
        /// <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_TianLongTu_Q17255" />
        /// </summary>
        public static (Boolean, Board) UnescapableGroup(Board board, Group targetGroup, Boolean koEnabled = true)
        {
            Group group = board.GetCurrentGroup(targetGroup);
            if (group.Liberties.Count != 1) return (false, null);

            //check escape by capture
            Board captureBoard = EscapeByCapture(board, group, koEnabled);
            if (captureBoard != null)
                return (false, captureBoard);

            //make move at liberty
            Board escapeBoard = MakeMoveAtLiberty(board, group);

            //recursive connect and die
            if (escapeBoard == null || escapeBoard.MoveGroupLiberties == 1 || CheckConnectAndDie(escapeBoard, group, !koEnabled))
                return (true, escapeBoard);

            return (false, escapeBoard);
        }

        /// <summary>
        /// Escape by capture.
        /// Check snapback <see cref="UnitTestProject.AtariResponseMoveTest.AtariResponseMoveTest_Scenario_TianLongTu_Q16605" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanQiJing_Weiqi101_2282" />
        /// Connect and die <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_XuanXuanGo_B32" />
        /// Connect and die for move group <see cref="UnitTestProject.ImmovableTest.ImmovableTest_Scenario_GuanZiPu_A3" />
        /// </summary>
        public static Board EscapeByCapture(Board board, Group group, Boolean koEnabled = true)
        {
            foreach (Group target in AtariHelper.AtariByGroup(board, group, koEnabled))
            {
                //make capture move
                (_, Board b) = ImmovableHelper.IsSuicidalOnCapture(board, target, koEnabled);
                if (b == null) continue;
                //connect and die
                if (CheckConnectAndDie(b, group, !koEnabled))
                    continue;
                return b;
            }
            return null;
        }
        #endregion

        #region suicide at big tiger mouth
        /// <summary>
        /// Suicide at big tiger mouth.
        /// <see cref="UnitTestProject.FillKoEyeMoveTest.FillKoEyeMoveTest_Scenario_GuanZiPu_B3" /> 
        /// <see cref="UnitTestProject.FillKoEyeMoveTest.FillKoEyeMoveTest_Scenario_Corner_A85" /> 
        /// Check opponent at diagonal <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario_XuanXuanGo_A53_101Weiqi_2" />
        /// <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario6kyu13" />        
        /// Check groups at liberty <see cref="UnitTestProject.MustHaveNeutralMoveTest.MustHaveNeutralMoveTest_Scenario_Side_B19" />
        /// <see cref="UnitTestProject.MustHaveNeutralMoveTest.MustHaveNeutralMoveTest_Scenario_XuanXuanGo_A23" />
        /// <see cref="UnitTestProject.MustHaveNeutralMoveTest.MustHaveNeutralMoveTest_Scenario_XuanXuanQiJing_Weiqi101_7245" />
        /// <see cref="UnitTestProject.MustHaveNeutralMoveTest.MustHaveNeutralMoveTest_Scenario_TianLongTu_Q16827_2" />
        /// Check opponent survival move <see cref="UnitTestProject.FillKoEyeMoveTest.FillKoEyeMoveTest_Scenario_WindAndTime_Q29475" /> 
        /// <see cref="UnitTestProject.MustHaveNeutralMoveTest.MustHaveNeutralMoveTest_Scenario_XuanXuanQiJing_Weiqi101_7245_2" />
        /// <see cref="UnitTestProject.BaseLineKillerMoveTest.BaseLineKillerMoveTest_Scenario_XuanXuanQiJing_A53" /> 
        /// Check liberty fight <see cref="UnitTestProject.DailyGoProblems.DailyGoProblems_20260609_5" />
        /// Check covered eye survival <see cref="UnitTestProject.LifeCheckTest.LifeCheckTest_20230422_8" /> 
        /// </summary>
        public static (Boolean, Board) SuicideAtBigTigerMouth(GameTryMove tryMove)
        {
            Point move = tryMove.Move;
            Board tryBoard = tryMove.TryGame.Board;
            Board currentBoard = tryMove.CurrentGame.Board;
            Content c = tryMove.MoveContent;

            if (tryMove.MoveConnectAndDie) return (false, null);
            foreach (Point p in currentBoard.OpponentAtStoneNeighbour(move, c.Opposite()))
            {
                //check opponent at diagonal
                if (!tryBoard.GetDiagonalNeighbours().Intersect(tryBoard.GetStoneNeighbours(p)).Any(n => tryBoard[n] == c.Opposite()))
                    continue;
                Group eyeGroup = currentBoard.GetGroupAt(p);
                if (eyeGroup.Liberties.Count != 2) continue;
                Point liberty = eyeGroup.Liberties.First(n => !n.Equals(move));
                if (tryBoard.GetStoneAndDiagonalNeighbours().Any(n => n.Equals(liberty))) continue;

                //check if all non killable groups
                List<Group> opponentGroups = currentBoard.GetGroupsFromStoneNeighbours(liberty, c);
                if (opponentGroups.Any() && WallHelper.TargetWithAllNonKillableGroups(currentBoard, opponentGroups))
                    continue;

                //make move at liberty
                (Boolean connectAndDie, Board b) = ImmovableHelper.ConnectAndDieMove(currentBoard, liberty, c, true, false);
                if (b == null || WallHelper.TargetWithAllNonKillableGroups(b))
                    continue;

                //check covered eye survival
                if (b.GetGroupsFromStoneNeighbours(move, c.Opposite()).Count == 1 && EyeHelper.FindCoveredEye(b, move, c)) continue;

                if (connectAndDie)
                {
                    //check suicide move
                    if (CheckSuicideMoveAtBigTigerMouth(tryMove, b))
                        return (true, b);
                    continue;
                }

                //check groups at liberty
                foreach (Point q in b.MoveGroup.Liberties.Where(n => !n.Equals(move)))
                {
                    List<Group> ngroups = b.GetGroupsFromStoneNeighbours(q, c.Opposite()).Where(n => !n.Equals(b.MoveGroup)).ToList();
                    if (!WallHelper.StrongGroups(b, ngroups))
                        return (true, b);
                }

                //check opponent survival move
                if (b.MoveGroupLiberties != 2) continue;
                if (b.MoveGroup.Points.Count >= 3)
                {
                    //make block move
                    Point liberty2 = b.MoveGroup.Liberties.First(n => !n.Equals(move));
                    (Boolean suicidal, Board b2) = ImmovableHelper.IsSuicidalMove(liberty2, c.Opposite(), b, true);
                    if (suicidal) continue;
                    List<Point> npoints = b2.GetStoneNeighbours().Where(n => b2[n] != c.Opposite() && !n.Equals(b.Move.Value)).ToList();
                    if (npoints.Any(n => !WallHelper.NoEyeForSurvival(b2, n, c.Opposite())))
                        return (true, b);
                }

                //check liberty fight
                if (tryBoard.GetNeighbourGroups().Any(n => ImmovableHelper.CheckConnectAndDie(tryBoard, n) && !ImmovableHelper.CheckConnectAndDie(currentBoard, n)) && LinkHelper.FindDiagonalCutForLibertyFight(tryBoard))
                    return (true, null);
            }

            //check three liberty group
            if (CheckThreeLibertyGroupAtBigTigerMouth(tryBoard, currentBoard))
                return (true, null);
            return (false, null);
        }

        /// <summary>
        /// Check suicide move at big tiger mouth.
        /// Check ko fight <see cref="UnitTestProject.FillKoEyeMoveTest.FillKoEyeMoveTest_Scenario_TianLongTu_Q16867" /> 
        /// <see cref="UnitTestProject.FillKoEyeMoveTest.FillKoEyeMoveTest_Scenario_GuanZiPu_Q14906" /> 
        /// Check one liberty group <see cref="UnitTestProject.MustHaveNeutralMoveTest.MustHaveNeutralMoveTest_Scenario_TianLongTu_Q17132" /> 
        /// Check eye at liberty <see cref="UnitTestProject.SuicidalRedundantMoveTest.SuicidalRedundantMoveTest_Scenario6kyu13" /> 
        /// Check strong neighbour groups <see cref="UnitTestProject.FillKoEyeMoveTest.FillKoEyeMoveTest_Scenario_GuanZiPu_B3" /> 
        /// </summary>
        private static Boolean CheckSuicideMoveAtBigTigerMouth(GameTryMove tryMove, Board b)
        {
            Board currentBoard = tryMove.CurrentGame.Board;
            Board tryBoard = tryMove.TryGame.Board;
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            //check ko fight
            if (KoHelper.IsKoFight(currentBoard, move, c).Item1)
                return true;
            //check one liberty group
            if (currentBoard.OneLibertyNeighbourGroup(b.Move.Value, c.Opposite()).Any(n => n.Points.Count >= 3))
                return true;
            //check eye at liberty
            if (EyeHelper.FindEye(currentBoard, b.Move.Value, c) && b.MoveGroupLiberties == 2 && ImmovableHelper.CheckConnectAndDie(b))
                return true;
            //check connect and die
            (Boolean connectAndDie, Board linkBoard) = ImmovableHelper.ConnectAndDieMove(b, move, c, true, false);
            if (connectAndDie) return false;
            //check strong neighbour groups
            if (linkBoard != null && !WallHelper.StrongNeighbourGroups(linkBoard, b.Move.Value, c))
                return true;
            return false;
        }

        /// <summary>
        /// Check three liberty group at big tiger mouth.
        /// Check capture at liberty <see cref="UnitTestProject.FillKoEyeMoveTest.FillKoEyeMoveTest_Scenario5dan18_2" />
        /// Check suicidal group <see cref="UnitTestProject.FillKoEyeMoveTest.FillKoEyeMoveTest_Scenario5dan18_3" /> 
        /// <see cref="UnitTestProject.FillKoEyeMoveTest.FillKoEyeMoveTest_Scenario5dan18_4" /> 
        /// </summary>
        public static Boolean CheckThreeLibertyGroupAtBigTigerMouth(Board tryBoard, Board currentBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            foreach (Group eyeGroup in LinkHelper.GetPreviousMoveGroup(currentBoard, tryBoard))
            {
                if (eyeGroup.Liberties.Count != 3) continue;
                foreach (Point liberty in eyeGroup.Liberties)
                {
                    if (liberty.Equals(move)) continue;
                    if (!EyeHelper.IsCovered(tryBoard, liberty, c)) continue;
                    foreach (Group group in tryBoard.GetGroupsFromStoneNeighbours(liberty, c.Opposite()))
                    {
                        if (group.Equals(tryBoard.MoveGroup)) continue;
                        if (WallHelper.TargetWithAllNonKillableGroups(tryBoard, group)) continue;
                        //check capture at liberty
                        if (group.Liberties.Count == 1 && group.Points.Count >= 3)
                        {
                            Board b = currentBoard.MakeMoveOnNewBoard(group.Liberties.First(), c);
                            if (ImmovableHelper.TwoAndThreeLibertiesConnectAndDie(b, group))
                                return true;
                        }
                        //check suicidal group
                        if (ImmovableHelper.TwoAndThreeLibertiesConnectAndDie(tryBoard, group)) continue;
                        if (ImmovableHelper.TwoAndThreeLibertiesConnectAndDie(currentBoard, group))
                            return true;
                    }
                }
            }
            return false;
        }
        #endregion

        #region common functions
        /// <summary>
        /// Escape capture link.
        /// <see cref="UnitTestProject.CoveredEyeMoveTest.CoveredEyeMoveTest_Scenario_XuanXuanGo_A26_3" />
        /// </summary>
        public static Boolean EscapeCaptureLink(Board board, Group targetGroup)
        {
            foreach (Board b in GameHelper.GetMoveBoards(board, targetGroup.Liberties, targetGroup.Content))
            {
                if (!LinkHelper.IsAbsoluteLinkForGroups(board, b)) continue;
                Group target = b.GetCurrentGroup(targetGroup);
                if (target.Liberties.Count > 2 || WallHelper.IsNonKillableGroup(b, target))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Pre-atari move. 
        /// <see cref="UnitTestProject.PreAtariMoveTest.PreAtariMoveTest_ScenarioHighLevel18" />
        /// <see cref="UnitTestProject.PreAtariMoveTest.PreAtariMoveTest_Scenario_TianLongTu_Q16594" />
        /// <see cref="UnitTestProject.PreAtariMoveTest.PreAtariMoveTest_Scenario_WindAndTime_Q30370" />
        /// <see cref="UnitTestProject.PreAtariMoveTest.PreAtariMoveTest_Scenario_TianLongTu_Q16747" />
        /// Check one point target group <see cref="UnitTestProject.PreAtariMoveTest.PreAtariMoveTest_Scenario_Corner_A125" />
        /// Check unescapable group <see cref="UnitTestProject.PreAtariMoveTest.PreAtariMoveTest_Scenario_Corner_A85" />
        /// <see cref="UnitTestProject.PreAtariMoveTest.PreAtariMoveTest_Scenario_WuQingYuan_Q31154" />
        /// <see cref="UnitTestProject.DailyGoProblems.DailyGoProblems_20261228_7" />
        /// Two pre-atari moves <see cref="UnitTestProject.PreAtariMoveTest.PreAtariMoveTest_Scenario_Corner_A55" />
        /// </summary>
        public static Boolean PreAtariMove(GameTryMove tryMove)
        {
            Board currentBoard = tryMove.CurrentGame.Board;
            Board tryBoard = tryMove.TryGame.Board;
            Point move = tryBoard.Move.Value;
            Content c = tryBoard.MoveGroup.Content;
            foreach (Group targetGroup in tryBoard.GetGroupsFromStoneNeighbours())
            {
                if (targetGroup.Liberties.Count != 2) continue;
                //check connect and die at each liberty
                foreach (Board b in GameHelper.GetMoveBoards(tryBoard, targetGroup.Liberties, c))
                {
                    if (b.MoveGroup.Points.Count != 1 || b.GetGroupsFromStoneNeighbours().Count == 1) continue;
                    if (EyeHelper.IsCovered(b, b.Move.Value, c.Opposite())) continue;
                    //check connect and die
                    if (!UnescapableGroup(b, targetGroup).Item1) continue;
                    //check escape move
                    if (!ImmovableHelper.ConnectAndDieMove(tryBoard, b.Move.Value, c.Opposite(), false).Item1)
                    {
                        //check one point target group
                        if (targetGroup.Points.Count == 1 && !LinkHelper.GetDiagonalGroupsWithAllLiberties(currentBoard, targetGroup).Any())
                            continue;
                        return true;
                    }
                }
                //check unescapable group       
                foreach (Point liberty in currentBoard.GetGroupLiberties(targetGroup))
                {
                    if (liberty.Equals(move) || !ImmovableHelper.IsSuicidalMove(tryBoard, liberty, c.Opposite())) continue;
                    Board b = currentBoard.MakeMoveOnNewBoard(liberty, c.Opposite());
                    if (b == null) continue;
                    foreach (Group group in b.AtariTargets)
                    {
                        if (!UnescapableGroup(b, group).Item1) continue;
                        if (GroupHelper.IsSingleGroupWithinKillerGroup(b, group)) continue;
                        return true;
                    }
                }
            }
            //check one point diagonal group
            if (CheckPreAtariAtOnePointDiagonalGroup(tryMove))
                return true;
            return false;
        }

        /// <summary>
        /// Check pre-atari at one point diagonal group. 
        /// <see cref="UnitTestProject.DailyGoProblems.DailyGoProblems_20261130_8" />
        /// </summary>
        public static Boolean CheckPreAtariAtOnePointDiagonalGroup(GameTryMove tryMove)
        {
            Board tryBoard = tryMove.TryGame.Board;
            Content c = tryBoard.MoveGroup.Content;
            if (tryBoard.PointWithinMiddleArea()) return false;
            foreach (Group group in tryBoard.OpponentGroupsAtDiagonalNeighbour())
            {
                if (group.Points.Count != 1) continue;
                if (!LinkHelper.GetDiagonalsAtStoneNeighbours(tryBoard, group.Points.First(), c).Any()) continue;
                foreach ((Group dgroup, Link<Point> dlink) in LinkHelper.GetDiagonalGroupsWithoutCut(group, tryBoard))
                {
                    List<Point> points = LinkHelper.PointsBetweenDiagonals(dlink);
                    Point p = points.FirstOrDefault(n => tryBoard[n] == Content.Empty);
                    if (p.IsEmpty() || !tryBoard.PointWithinMiddleArea(p)) continue;
                    Point? q = ImmovableHelper.FindTigerMouth(tryBoard, p, c.Opposite());
                    if (q == null || tryBoard.PointWithinMiddleArea(q)) continue;
                    return true;
                }
            }
            return false;
        }
        #endregion
    }
}
