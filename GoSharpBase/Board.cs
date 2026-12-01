using System;
using System.Collections.Generic;
using System.Linq;

namespace Go
{
    [Serializable]
    public class Board
    {
        public int SizeY { get { return content.GetLength(0); } }
        public int SizeX { get { return content.GetLength(1); } }
        private Content[,] content { get; set; }
        private List<Group> GroupCache = new List<Group>();
        public Group[,] GroupCacheFromPoint { get; set; }

        public Group MoveGroup { get; set; }
        public Point? KoCapture;
        public Boolean IsRandomMove { get; set; }
        public KoCheck KoGameCheck { get; set; }
        public List<Group> CapturedList = new List<Group>();
        public List<Point> LastMoves = new List<Point>();

        public Dictionary<Content, List<Group>> KillerGroups { get; set; }
        public Group[,] BlackKillerGroupCache { get; set; }
        public Group[,] WhiteKillerGroupCache { get; set; }

        private Point? move;
        public Point? Move
        {
            get
            {
                return move;
            }
            set
            {
                move = value;
                if (move != null)
                    LastMoves.Add(move.Value);
            }
        }

        private List<Group> atariTargets;
        public List<Group> AtariTargets
        {
            get
            {
                if (atariTargets == null)
                    atariTargets = OneLibertyNeighbourGroup();
                return atariTargets;
            }
            set
            {
                atariTargets = value;
            }
        }

        public GameInfo GameInfo { get; set; }
        public static readonly Point PassMove = new Point(-1, -1);
        public Boolean IsPassMove
        {
            get
            {
                return move != null && move.Equals(PassMove);
            }
        }

        public Board(int sx, int sy)
        {
            content = new Content[sx, sy];
        }

        public Board(GameInfo gameInfo) : this(gameInfo.BoardSizeX, gameInfo.BoardSizeY)
        {
            this.GameInfo = gameInfo;
        }

        /// <summary>
        /// Create a new board based on last board.
        /// </summary>
        public Board(Board fromBoard)
        {
            content = new Content[fromBoard.SizeX, fromBoard.SizeY];
            Array.Copy(fromBoard.content, content, content.Length);

            this.GameInfo = fromBoard.GameInfo;
            this.MoveGroup = fromBoard.MoveGroup;
            this.move = fromBoard.Move;
            this.KoCapture = fromBoard.KoCapture;
            this.IsRandomMove = fromBoard.IsRandomMove;
            this.KoGameCheck = fromBoard.KoGameCheck;
            this.LastMoves.AddRange(fromBoard.LastMoves);
            this.GroupCache.AddRange(fromBoard.GroupCache);
            if (fromBoard.GroupCacheFromPoint != null)
            {
                GroupCacheFromPoint = new Group[fromBoard.SizeX, fromBoard.SizeY];
                Array.Copy(fromBoard.GroupCacheFromPoint, GroupCacheFromPoint, GroupCacheFromPoint.Length);
            }
        }

        /// <summary>
        /// Get and set content.
        /// </summary>
        public Content this[int x, int y]
        {
            get
            {
                return GetContentAt(x, y);
            }
            set
            {
                SetContentAt(x, y, value);
            }
        }

        public Content this[Point n]
        {
            get
            {
                return GetContentAt(n.x, n.y);
            }
            set
            {
                SetContentAt(n.x, n.y, value);
            }
        }

        private Content GetContentAt(int x, int y)
        {
            return content[x, y];
        }

        /// <summary>
        /// Set content at point.
        /// </summary>
        private void SetContentAt(int x, int y, Content c)
        {
            content[x, y] = c;
            ClearGroupCache();
        }

        /// <summary>
        /// Clear group cache.
        /// </summary>
        public void ClearGroupCache()
        {
            GroupCache.Clear();
            GroupCacheFromPoint = null;
            KillerGroups = null;
            BlackKillerGroupCache = null;
            WhiteKillerGroupCache = null;
            AtariTargets = null;
            CapturedList.Clear();
        }

        /// <summary>
        /// Last move.
        /// </summary>
        public Point? LastMove
        {
            get
            {
                if (this.LastMoves.Count == 0) return null;
                return this.LastMoves[this.LastMoves.Count - 1];
            }
        }

        /// <summary>
        /// Is atari move.
        /// </summary>
        public bool IsAtariMove
        {
            get
            {
                return AtariTargets.Count > 0;
            }
        }

        /// <summary>
        /// Move group liberties.
        /// </summary>
        public int MoveGroupLiberties
        {
            get
            {
                if (this.MoveGroup == null) return 0;
                return this.MoveGroup.Liberties.Count;
            }
        }

        /// <summary>
        /// Get move liberties.
        /// </summary>
        public List<Point> GetMoveLiberties(Point? p = null)
        {
            if (p == null) p = this.Move.Value;
            return GetStoneNeighbours(p).Where(n => this[n] == Content.Empty).ToList();
        }

        #region capture
        /// <summary>
        /// Captured points.
        /// </summary>
        public IEnumerable<Point> CapturedPoints
        {
            get
            {
                foreach (Group group in CapturedList)
                {
                    foreach (Point p in group.Points)
                        yield return p;
                }
            }
        }

        /// <summary>
        /// Is captured group.
        /// </summary>
        public Boolean IsCapturedGroup(Group group)
        {
            return this.CapturedPoints.Any(t => t.Equals(group.Points.First()));
        }

        /// <summary>
        /// Get captured groups.
        /// </summary>
        public HashSet<Group> GetCapturedGroups(Point p)
        {
            Content c = this[p];
            HashSet<Group> captures = new HashSet<Group>();
            foreach (Group ngroup in GetGroupsFromStoneNeighbours(p, c))
            {
                if (ngroup.Liberties.Count == 0)
                    captures.Add(ngroup);
            }
            return captures;
        }

        /// <summary>
        /// Capture.
        /// </summary>
        private List<Group> Capture(IEnumerable<Group> captures)
        {
            foreach (Group g in captures)
            {
                List<Point> captured = g.Points.ToList();
                captured.ForEach(p => this[p] = Content.Empty);
            }
            return captures.ToList();
        }
        #endregion

        #region get group
        /// <summary>
        /// Get group at point.
        /// </summary>
        public Group GetGroupAt(Point p)
        {
            if (GroupCacheFromPoint == null) GroupCacheFromPoint = new Group[SizeX, SizeY];
            Group group = GroupCacheFromPoint[p.x, p.y];
            if (group == null)
            {
                group = new Group(this[p]);
                if (group.Content == Content.Empty)
                    throw new Exception("Group content cannot be empty.");
                RecursiveAddPoint(group, p);
                GroupCache.Add(group);
            }
            return group;
        }

        /// <summary>
        /// Recursive add point to group.
        /// </summary>
        public void RecursiveAddPoint(Group group, Point p)
        {
            if (this[p] == group.Content)
            {
                if (group.Points.Contains(p)) return;
                group.Points.Add(p);
                GroupCacheFromPoint[p.x, p.y] = group;
                List<Point> stoneNeighbours = GetStoneNeighbours(p);
                stoneNeighbours.ForEach(n => RecursiveAddPoint(group, n));
            }
            else
            {
                group.AddNeighbour(p, this[p] == Content.Empty);
            }
        }

        /// <summary>
        /// Get neighbour groups.
        /// </summary>
        public List<Group> GetNeighbourGroups(Group group = null)
        {
            if (group == null) group = this.MoveGroup;
            Content c = group.Content.Opposite();
            HashSet<Group> neighbourGroups = new HashSet<Group>();
            foreach (Point p in group.Neighbours)
            {
                if (this[p] != c) continue;
                neighbourGroups.Add(this.GetGroupAt(p));
            }
            return neighbourGroups.ToList();
        }

        /// <summary>
        /// Get groups from stone neighbours.
        /// </summary>
        public List<Group> GetGroupsFromStoneNeighbours(Point? p = null, Content c = Content.Unknown)
        {
            List<Point> stoneNeighbours = OpponentAtStoneNeighbour(p, c);
            return this.GetGroupsFromPoints(stoneNeighbours).ToList();
        }

        /// <summary>
        /// Get groups from points.
        /// </summary>
        public HashSet<Group> GetGroupsFromPoints(List<Point> points)
        {
            HashSet<Group> groups = new HashSet<Group>();
            foreach (Point p in points)
            {
                Group group = this.GetGroupAt(p);
                if (!groups.Contains(group)) groups.Add(group);
            }
            return groups;
        }

        /// <summary>
        /// Get current group from previous group.
        /// </summary>
        public Group GetCurrentGroup(Group group)
        {
            return this.GetGroupAt(group.Points.First());
        }

        /// <summary>
        /// Get group liberties.
        /// </summary>
        public List<Point> GetGroupLiberties(Group group)
        {
            return this.GetCurrentGroup(group).Liberties.ToList();
        }

        /// <summary>
        /// Get liberties of groups.
        /// </summary>
        public HashSet<Point> GetLibertiesOfGroups(List<Group> targetGroups)
        {
            HashSet<Point> libertyPoints = new HashSet<Point>();
            targetGroups.ForEach(group => GetGroupLiberties(group).ForEach(p => libertyPoints.Add(p)));
            return libertyPoints;
        }

        /// <summary>
        /// One liberty neighbour group.
        /// </summary>
        public List<Group> OneLibertyNeighbourGroup(Point? p = null, Content c = Content.Unknown)
        {
            return this.GetGroupsFromStoneNeighbours(p, c).Where(n => n.Liberties.Count == 1).ToList();
        }

        /// <summary>
        /// One liberty neighbour group.
        /// </summary>
        public List<Group> OneLibertyNeighbourGroup(Group group)
        {
            return GetNeighbourGroups(group).Where(n => n.Liberties.Count == 1).ToList();
        }
        #endregion

        #region stone and diagonal neighbours
        /// <summary>
        /// Get stone neighbours.
        /// </summary>
        public List<Point> GetStoneNeighbours(Point? p = null)
        {
            if (p == null) p = this.Move.Value;
            int x = p.Value.x; int y = p.Value.y;
            List<Point> rc = new List<Point>();
            if (x > 0) rc.Add(new Point(x - 1, y));
            if (x < SizeX - 1) rc.Add(new Point(x + 1, y));
            if (y > 0) rc.Add(new Point(x, y - 1));
            if (y < SizeY - 1) rc.Add(new Point(x, y + 1));
            return rc;
        }

        /// <summary>
        /// Get diagonal neighbours.
        /// </summary>
        public List<Point> GetDiagonalNeighbours(Point? p = null)
        {
            List<Point> rc = new List<Point>();
            if (p == null) p = this.Move.Value;
            int x = p.Value.x;
            int y = p.Value.y;
            if (x > 0 && y > 0) rc.Add(new Point(x - 1, y - 1));
            if (x < SizeX - 1 && y < SizeY - 1) rc.Add(new Point(x + 1, y + 1));
            if (y > 0 && x < SizeX - 1) rc.Add(new Point(x + 1, y - 1));
            if (x > 0 && y < SizeY - 1) rc.Add(new Point(x - 1, y + 1));
            return rc;
        }

        /// <summary>
        /// Get stone and diagonal neighbours.
        /// </summary>
        public List<Point> GetStoneAndDiagonalNeighbours(Point? p = null)
        {
            if (p == null) p = this.Move.Value;
            return GetStoneNeighbours(p).Union(GetDiagonalNeighbours(p)).ToList();
        }

        /// <summary>
        /// Opponent at stone neighbour.
        /// </summary>
        public List<Point> OpponentAtStoneNeighbour(Point? p = null, Content c = Content.Unknown)
        {
            if (p == null) p = this.Move.Value;
            if (c == Content.Unknown) c = this[p.Value];
            return this.GetStoneNeighbours(p).Where(n => this[n] == c.Opposite()).ToList();
        }

        /// <summary>
        /// Opponent groups at diagonal neighbour.
        /// </summary>
        public HashSet<Group> OpponentGroupsAtDiagonalNeighbour(Point? p = null, Content c = Content.Unknown)
        {
            if (p == null) p = this.Move.Value;
            if (c == Content.Unknown) c = this[p.Value];
            List<Point> opponentPoints = this.GetDiagonalNeighbours(p).Where(n => this[n] == c.Opposite()).ToList();
            return this.GetGroupsFromPoints(opponentPoints);
        }

        /// <summary>
        /// Opponent groups at stone and diagonal neighbour.
        /// </summary>
        public HashSet<Group> OpponentGroupsAtStoneAndDiagonalNeighbour(Point? p = null, Content c = Content.Unknown)
        {
            if (p == null) p = this.Move.Value;
            if (c == Content.Unknown) c = this[p.Value];
            List<Point> opponentPoints = this.GetStoneAndDiagonalNeighbours(p).Where(n => this[n] == c.Opposite()).ToList();
            return this.GetGroupsFromPoints(opponentPoints);
        }
        #endregion

        #region make move
        /// <summary>
        /// Make move on new board.
        /// </summary>
        public Board MakeMoveOnNewBoard(Point p, Content c, Boolean overrideKo = false)
        {
            if (GetStoneNeighbours(p).All(q => this[q] == c.Opposite()))
            {
                List<Group> eyeGroups = GetGroupsFromStoneNeighbours(p, c);
                if (eyeGroups.All(n => n.Liberties.Count > 1)) return null;
                if (!overrideKo)
                {
                    List<Group> groups = eyeGroups.Where(n => n.Liberties.Count == 1).ToList();
                    if (groups.Count == 1 && groups.First().Points.Count == 1) return null;
                }
            }
            Board board = new Board(this);
            if (board.InternalMakeMove(p, c, overrideKo) == MakeMoveResult.Legal)
                return board;
            return null;
        }

        /// <summary>
        /// Internal make move.
        /// </summary>
        public MakeMoveResult InternalMakeMove(Point p, Content c, Boolean overrideKo = false)
        {
            this.CapturedList.Clear();
            Point? koCapture = KoCapture;
            KoCapture = null;
            IsRandomMove = false;

            if (p.Equals(PassMove))
            {
                Move = p;
                return MakeMoveResult.Pass;
            }
            else if (this[p] != Content.Empty)
                return MakeMoveResult.NotEmpty;

            //make new move
            this[p] = c;
            HashSet<Group> capturedGroups = GetCapturedGroups(p);

            //check for ko move
            if (capturedGroups.Count == 1 && capturedGroups.First().Points.Count == 1 && this.GetStoneNeighbours(p).All(n => this[n] == c.Opposite()))
            {
                if (koCapture != null && !overrideKo && p.Equals(koCapture))
                {
                    this[p] = Content.Empty;
                    KoCapture = koCapture;
                    return MakeMoveResult.KoBlocked;
                }
                KoCapture = capturedGroups.First().Points.First();
            }
            this.CapturedList = Capture(capturedGroups);
            MoveGroup = GetGroupAt(p);

            //suicide move
            if (capturedGroups.Count == 0 && MoveGroupLiberties == 0)
            {
                this[p] = Content.Empty;
                return MakeMoveResult.Suicide;
            }
            Move = p;
            return MakeMoveResult.Legal;
        }


        public MakeMoveResult InternalMakeMove(int x, int y, Content c, Boolean overrideKo = false)
        {
            Point p = new Point(x, y);
            return InternalMakeMove(p, c, overrideKo);
        }
        #endregion

        #region common functions
        /// <summary>
        /// Point within board.
        /// </summary>
        public Boolean PointWithinBoard(int x, int y)
        {
            return (x >= 0 && x <= SizeX - 1 && y >= 0 && y <= SizeY - 1);
        }

        public Boolean PointWithinBoard(Point? p = null)
        {
            if (p == null) p = this.Move.Value;
            return PointWithinBoard(p.Value.x, p.Value.y);
        }

        /// <summary>
        /// Point within middle area of board.
        /// </summary>
        public Boolean PointWithinMiddleArea(Point? p = null)
        {
            if (p == null) p = this.Move.Value;
            int x = p.Value.x; int y = p.Value.y;
            return (x > 0 && x < SizeX - 1 && y > 0 && y < SizeY - 1);
        }

        /// <summary>
        /// Corner point.
        /// </summary>
        public Boolean CornerPoint(Point? p = null)
        {
            if (p == null) p = this.Move.Value;
            int x = p.Value.x; int y = p.Value.y;
            return (x == 0 || x == SizeX - 1) && (y == 0 || y == SizeY - 1);
        }

        /// <summary>
        /// Resolve atari.
        /// </summary>
        public static Boolean ResolveAtari(Board currentBoard, Board tryBoard)
        {
            Point move = tryBoard.Move.Value;
            Content c = tryBoard[move];
            //capture stones to resolve atari
            if (tryBoard.CapturedList.Any(n => currentBoard.OneLibertyNeighbourGroup(n).Any()))
                return true;

            //check group liberty
            if (tryBoard.MoveGroupLiberties == 1) return false;
            if (currentBoard.OneLibertyNeighbourGroup(move, c.Opposite()).Any())
                return true;
            return false;
        }

        /// <summary>
        /// Get closest points to specific point.
        /// </summary>
        public List<Point> GetClosestPoints(Point p, Content c = Content.Unknown, int maxDistance = 2, int minDistance = 1)
        {
            int x = p.x;
            int y = p.y;
            if (c == Content.Unknown) c = this[x, y];
            List<Point> result = new List<Point>();
            for (int i = minDistance; i <= maxDistance; i++)
            {
                for (int j = -i; j <= i - 1; j++)
                {
                    if (PointWithinBoard(x - i, y - j) && this[x - i, y - j] == c)
                        result.Add(new Point(x - i, y - j)); //left
                    if (PointWithinBoard(x + j, y - i) && this[x + j, y - i] == c)
                        result.Add(new Point(x + j, y - i)); //top
                    if (PointWithinBoard(x + i, y + j) && this[x + i, y + j] == c)
                        result.Add(new Point(x + i, y + j)); //right
                    if (PointWithinBoard(x - j, y + i) && this[x - j, y + i] == c)
                        result.Add(new Point(x - j, y + i)); //bottom
                }
            }
            //exclude all corners
            result.RemoveAll(r => Math.Abs(r.x - x) >= Math.Max(2, maxDistance) && Math.Abs(r.x - x) == Math.Abs(r.y - y));
            //exclude all from same group
            if (this[p] == c)
            {
                Group group = GetGroupAt(p);
                result.RemoveAll(r => GetGroupAt(r) == group);
            }
            return result;
        }

        /// <summary>
        /// Is point next to corner.
        /// </summary>
        public Boolean IsPointNextToCorner(Point? p = null)
        {
            if (p == null) p = Move.Value;
            return GetStoneNeighbours(p).Any(n => CornerPoint(n));
        }

        /// <summary>
        /// Is point above side.
        /// </summary>
        public Boolean IsPointAboveSide(Point? p = null)
        {
            if (p == null) p = Move.Value;
            return GetStoneNeighbours(p).Any(n => !PointWithinMiddleArea(n));
        }

        /// <summary>
        /// Print board.
        /// </summary>
        public override string ToString()
        {
            string rc = "\n" + new String(' ', 4);
            for (int j = 0; j < SizeX; j++)
            {
                rc += j.ToString().PadRight(2, ' ');
            }
            for (int i = 0; i < SizeY; i++)
            {
                rc += "\n" + i.ToString().PadLeft(3, ' ') + " ";
                for (int j = 0; j < SizeX; j++)
                {

                    if (content[j, i] == Content.Empty) rc += ".";
                    else if (content[j, i] == Content.Black) rc += "X";
                    else rc += "O";
                    rc += " ";
                }
            }
            return rc;
        }

        /// <summary>
        /// Print setup script.
        /// </summary>
        public String PrintSetupScript()
        {
            string rc = "";
            for (int i = 0; i < SizeX; i++)
            {
                for (int j = 0; j < SizeY; j++)
                {
                    Content c = this[i, j];
                    if (c != Content.Empty)
                        rc += "g.SetupMove(" + i + ", " + j + ", Content." + c.ToString() + ");\n";
                }
            }
            return rc;
        }

        /// <summary>
        /// Compare two boards to check for recursion. 
        /// </summary>
        public override bool Equals(object value)
        {
            Board compareBoard = (Board)value;
            for (int y = 8; y <= 18; y++)
            {
                for (int x = 0; x <= 18; x++)
                {
                    if (content[x, y] != compareBoard[x, y])
                        return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Get last moves in string.
        /// </summary>
        public String GetLastMoves()
        {
            return this.LastMoves.GetConcatenatedString();
        }
        #endregion
    }
}
