#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using Dravio.Core.Procedural;
using Dravio.Domain.State;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    // AN08 §B. The same pose channels drive wings, pincers and stone arms.
    // A rig maps only the silhouette; combat size, health and timing stay in the replay.
    internal static class IslandBattleFoes
    {
        static V3 P(float x, float y, float z) => new V3(x, y, z);

        static EnemyDef Enemy(string id) =>
            id != null && PveCatalog.P1.Enemies.TryGetValue(id, out var def) ? def : null;

        public static bool IsBoss(string enemyRef) => Enemy(enemyRef)?.Boss == true;

        public static string Element(string enemyRef) => Enemy(enemyRef)?.Element;

        public static Color Tint(string enemyRef, string key)
        {
            switch (key)
            {
                case "slate": return Color.Lerp(Tokens.Element("dark"), Tokens.Element("water"), .18f);
                case "gold": return Color.Lerp(Tokens.BrandPrimary, Tokens.Element("fire"), .19f);
                case "glint": return Color.Lerp(Tokens.Element("light"), Color.white, .5f);
                case "jade": return Color.Lerp(Tokens.SuccessText, Tokens.Info, .39f);
                case "moss": return Color.Lerp(MeshKit.Nature("bush"), MeshKit.Nature("flower2"), .34f);
                case "sail": return Color.Lerp(Tokens.Element("lightning"), Tokens.DangerText, .21f);
                case "ember": return Tokens.Element("fire");
                default: return MeshKit.Dragon(key, Tokens.Element(Enemy(enemyRef)?.Element));
            }
        }

        public static DragonModel Build(string enemyRef)
        {
            switch (enemyRef)
            {
                case "ENM_001": case "ENM_004": case "ENM_008": case "ENM_012": case "ENM_021":
                    return Beetle(enemyRef);
                case "ENM_002": return Wolf();
                case "ENM_003": return Bat();
                case "ENM_007": case "ENM_013": case "ENM_017": case "ENM_019": case "ENM_022": case "ENM_025":
                    return Golem(enemyRef);
                case "ENM_010": case "ENM_015": case "ENM_016": return Spirit();
                case "ENM_005": return DragonShapes.Build("FAM_004", 2, true);
                case "ENM_006": case "ENM_014": return Bird(enemyRef == "ENM_014");
                case "ENM_011": case "ENM_023": return Aquatic(IsBoss(enemyRef));
                case "ENM_020": case "ENM_024": return DragonShapes.Build("FAM_003", 2, true);
                default: return DragonShapes.Build("FAM_001", 2, true);
            }
        }

        static DragonModel Rig(string kind, V3 chest, V3 face, float top, V3 tail, V3 side)
        {
            var d = new DragonModel
            {
                FamilyId = kind, Middle = chest, HeadTop = P(0, top, face.Z),
                Head = new ProcMesh(), HeadPivot = face, TailPivot = tail
            };
            if (side.X > 0)
            {
                d.WingLPivot = P(-side.X, side.Y, side.Z);
                d.WingRPivot = side;
                d.WingL = new ProcMesh();
                d.WingR = new ProcMesh();
            }
            return d;
        }

        static void Eyes(ProcMesh head, float x, float y, float z)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var center = P(s * x, y, z);
                head.Ellipsoid("eye", center, P(.072f, .088f, .063f), 6, 4);
                head.Ellipsoid("glint", center + P(s * .024f, .023f, .042f), P(.025f, .038f, .025f), 5, 3);
            }
        }

        // A split shell hinges behind the thorax. A forked horn, crown and
        // contrasting plates keep the king readable even from the rear.
        static DragonModel Beetle(string id)
        {
            bool king = IsBoss(id), crab = id == "ENM_004", spider = id == "ENM_008";
            string plate = king ? "ember" : crab ? "gold" : "main";
            var d = Rig("ARP", P(0, .48f, 0), P(0, .48f, .44f), king ? 1.22f : .98f,
                P(0, .52f, -.12f), P(.22f, .39f, .49f));
            d.Body.Ellipsoid("slate", d.Middle, P(.46f, .32f, .51f), 10, 5);
            d.Body.Ellipsoid(plate, P(0, .6f, .18f), P(.44f, .29f, .32f), 9, 4);
            d.Tail.Ellipsoid("slate", P(0, 0, -.21f), P(.47f, .37f, .51f), 10, 5);
            d.Head.Ellipsoid("slate", V3.Zero, P(.31f, .25f, .29f), 8, 5);
            d.Head.Ellipsoid(plate, P(0, .13f, .005f), P(.33f, .16f, .28f), 8, 4);
            Eyes(d.Head, .175f, .008f, .217f);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Tail.Ellipsoid(plate, P(s * .2f, .105f, -.23f), P(.29f, .31f, .51f), 8, 5, s * 12);
                d.Tail.Ellipsoid(king ? "gold" : "glint", P(s * .33f, .34f, -.26f), P(.082f, .06f, .126f), 5, 3);
                int n = spider || crab ? 4 : 3;
                for (int i = 0; i < n; i++)
                {
                    float z = .32f - .65f * i / (n - 1);
                    var knee = P(s * (spider ? .77f : .57f), spider ? .58f : .41f, z * 1.42f);
                    d.Body.Segment("slate", P(s * .28f, .33f, z), knee, .083f, .068f, 5);
                    d.Body.Segment("slate", knee, P(knee.X + s * .1f, .02f, z * 1.84f), .076f, .018f, 5);
                    d.Body.Ellipsoid(plate, knee, P(.098f, .097f, .096f), 5, 3);
                }
                var claw = s < 0 ? d.WingL : d.WingR;
                claw.Segment("slate", V3.Zero, P(.13f * s, 0, .18f), .095f, .078f, 5);
                claw.Cone(crab ? "ember" : "glint", P(.13f * s, 0, .17f), crab ? .16f : .09f, .28f, 5, P(-s * .55f, .24f, 1));
                if (crab) claw.Cone("ember", P(.07f * s, 0, .21f), .09f, .21f, 5, P(-s, 0, .5f));
                if (king)
                {
                    d.Body.Cone("gold", P(s * .28f, .75f, .19f), .104f, .35f, 5, P(s * .51f, 1, -.43f));
                    d.Head.Cone("gold", P(0, .48f, .32f), .078f, .24f, 5, P(s * .9f, 1, 0));
                }
                else if (!crab)
                    d.Head.Segment("glint", P(s * .15f, .22f, 0), P(s * .33f, .47f, .16f), .032f, .014f, 4);
            }
            if (king) d.Head.Segment("gold", P(0, .16f, .17f), P(0, .49f, .32f), .108f, .065f, 6);
            return d;
        }

        static DragonModel Wolf()
        {
            var d = Rig("QWL", P(0, .56f, 0), P(0, .86f, .49f), 1.36f, P(0, .61f, -.41f), V3.Zero);
            d.Body.Ellipsoid("slate", d.Middle, P(.29f, .25f, .59f), 8, 5);
            d.Body.Ellipsoid("main", P(0, .7f, .26f), P(.39f, .39f, .36f), 8, 5);
            d.Head.Ellipsoid("main", V3.Zero, P(.29f, .27f, .29f), 8, 5);
            d.Head.Segment("glint", P(0, -.04f, .09f), P(0, -.084f, .426f), .16f, .084f, 6);
            d.Head.Ellipsoid("eye", P(0, -.064f, .411f), P(.094f, .059f, .065f), 6, 3);
            Eyes(d.Head, .164f, .024f, .216f);
            d.JawPivot = P(0, -.145f, .14f);
            d.Jaw = new ProcMesh();
            d.Jaw.Segment("glint", V3.Zero, P(0, -.02f, .23f), .066f, .044f, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Head.Cone("slate", P(.164f * s, .165f, 0), .147f, .36f, 4, P(.35f * s, 1, -.32f));
                d.Head.Cone("moss", P(.164f * s, .214f, .06f), .079f, .224f, 4, P(.35f * s, 1, -.28f));
                for (int i = 0; i < 3; i++)
                    d.Body.Cone(i == 1 ? "main" : "moss", P(.2f * s, .92f - .13f * i, .25f), .148f, .39f, 5, P(.46f * s, .3f - .27f * i, -1));
                for (int f = -1; f <= 1; f += 2)
                {
                    var knee = P(.19f * s, .27f, .33f * f - .06f);
                    d.Body.Segment("slate", P(.18f * s, .57f, .32f * f), knee, .14f, .08f, 5);
                    d.Body.Segment("slate", knee, P(.19f * s, .07f, .33f * f), .075f, .056f, 5);
                    d.Body.Ellipsoid("glint", P(.19f * s, .065f, .33f * f + .04f), P(.09f, .065f, .13f), 6, 4);
                }
            }
            d.Tail.Segment("main", V3.Zero, P(0, .22f, -.39f), .11f, .195f, 6);
            d.Tail.Cone("moss", P(0, .22f, -.39f), .196f, .35f, 6, P(0, 1, -.58f));
            return d;
        }

        static DragonModel Bat()
        {
            var d = Rig("QWG", P(0, .69f, 0), P(0, .88f, .19f), 1.44f, P(0, .59f, -.25f), P(.21f, .81f, 0));
            d.Body.Ellipsoid("slate", d.Middle, P(.29f, .36f, .33f), 8, 5);
            d.Body.Ellipsoid("sail", P(0, .62f, .147f), P(.202f, .232f, .19f), 6, 4);
            d.Head.Ellipsoid("slate", V3.Zero, P(.32f, .26f, .25f), 8, 5);
            d.Head.Ellipsoid("sail", P(0, -.06f, .25f), P(.094f, .063f, .052f), 5, 3);
            Eyes(d.Head, .153f, .018f, .209f);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Head.Cone("slate", P(s * .18f, .14f, 0), .165f, .48f, 4, P(s * .55f, 1, -.21f));
                d.Head.Cone("jade", P(s * .21f, .172f, .074f), .092f, .32f, 4, P(s * .55f, 1, -.21f));
                d.Head.Cone("glint", P(s * .091f, -.089f, .199f), .036f, .109f, 5, P(0, -1, .15f));
                d.Body.Cone("slate", P(s * .131f, .48f, -.093f), .085f, .17f, 5, P(0, -1, -.5f));
                var wing = s < 0 ? d.WingL : d.WingR;
                var elbow = P(.47f * s, .36f, .14f);
                wing.Segment("slate", V3.Zero, elbow, .072f, .05f, 6);
                wing.Cone("jade", elbow, .094f, .19f, 4, P(.12f * s, 1, .54f));
                var previous = V3.Zero;
                for (int k = 0; k < 3; k++)
                {
                    var point = P(s * (.18f + .37f * k), -.30f + .12f * k, -.34f + .11f * k);
                    var scallop = V3.Lerp(V3.Lerp(previous, point, .5f), elbow, .33f);
                    wing.Sheet("sail", elbow, previous, scallop);
                    wing.Sheet("sail", elbow, scallop, point);
                    wing.Segment("slate", elbow, point, .031f, .014f, 4);
                    previous = point;
                }
            }
            d.Tail.Cone("slate", V3.Zero, .143f, .34f, 5, P(0, -.8f, -1));
            return d;
        }

        static DragonModel Golem(string id)
        {
            bool king = IsBoss(id);
            bool guardian = id == "ENM_013" || id == "ENM_019" || id == "ENM_025";
            string trim = king || id == "ENM_019" ? "gold" : "jade";
            var d = Rig("GLM", P(0, .71f, 0), P(0, 1.11f, .053f), guardian ? 1.52f : 1.42f, P(0, .72f, -.242f), P(.4f, .894f, 0));
            d.Body.Segment("main", P(0, .39f, 0), P(0, 1, 0), .28f, .459f, 6);
            d.Body.Ellipsoid(trim, P(0, .79f, .342f), P(.188f, .196f, .089f), 4, 2);
            d.Head.Box("slate", V3.Zero, P(.453f, .315f, .38f));
            d.Head.Box(trim, P(0, .016f, .195f), P(.295f, .078f, .033f));
            d.Head.Box("main", P(0, .162f, 0), P(.563f, .137f, .475f));
            for (int s = -1; s <= 1; s += 2)
            {
                d.Body.Box("slate", P(.19f * s, .271f, 0), P(.265f, .454f, .275f));
                d.Body.Box("main", P(.19f * s, .092f, .035f), P(.345f, .184f, .485f));
                var arm = s < 0 ? d.WingL : d.WingR;
                arm.Segment("slate", V3.Zero, P(.19f * s, -.402f, .104f), .14f, .113f, 5);
                arm.Ellipsoid("main", P(.091f * s, 0, 0), P(.267f, .221f, .284f), 6, 4);
                arm.Box("main", P(.19f * s, -.472f, .122f), P(.352f, .357f, .411f));
                arm.Box(trim, P(.19f * s, -.349f, .122f), P(.367f, .077f, .425f));
                if (guardian)
                {
                    d.Head.Cone(trim, P(s * .192f, .194f, 0), .101f, .244f, 4, P(s * .63f, 1, 0));
                    arm.Ellipsoid("slate", P(.195f * s, -.33f, .323f), P(.26f, .385f, .12f), 6, 4);
                    arm.Ellipsoid(trim, P(.195f * s, -.33f, .43f), P(.124f, .196f, .057f), 4, 2);
                }
                if (king) arm.Cone(trim, P(.136f * s, .161f, 0), .133f, .342f, 4, P(s * .39f, 1, 0));
            }
            d.Tail.Cone(trim, V3.Zero, .17f, .342f, 5, P(0, .25f, -1));
            return d;
        }

        static DragonModel Bird(bool owl)
        {
            var d = DragonShapes.Build("FAM_005", 2, true);
            d.Head.Cone("gold", P(0, -.032f, .299f), .119f, .244f, 5, P(0, -.27f, 1));
            if (owl)
                for (int s = -1; s <= 1; s += 2)
                {
                    d.Head.Ellipsoid("glint", P(.155f * s, .055f, .177f), P(.14f, .14f, .059f), 8, 4);
                    d.Head.Ellipsoid("eye", P(.155f * s, .055f, .227f), P(.079f, .079f, .043f), 7, 4);
                }
            return d;
        }

        static DragonModel Aquatic(bool king)
        {
            var d = DragonShapes.Build("FAM_006", 2, true);
            for (int i = -1; i <= 1; i++)
            {
                if (king)
                    d.Head.Cone("gold", P(i * .119f, .14f, 0), .092f, i == 0 ? .463f : .347f, 5, P(i * .35f, 1, -.3f));
                else
                    for (int s = -1; s <= 1; s += 2)
                        d.Body.Cone("dark", P(.14f * s, .546f, .23f * i), .082f, .212f, 5, P(s * .19f, 1, -.58f));
            }
            d.HeadTop = P(0, king ? 1.24f : .98f, d.HeadTop.Z);
            return d;
        }

        static DragonModel Spirit()
        {
            var d = Rig("SPR", P(0, .66f, 0), P(0, .938f, 0), 1.42f, P(0, .462f, 0), P(.23f, .718f, 0));
            d.Body.Ellipsoid("main", d.Middle, P(.297f, .338f, .29f), 7, 4);
            d.Head.Ellipsoid("main", V3.Zero, P(.374f, .349f, .381f), 8, 5);
            d.Head.Cone("accent", P(0, .247f, 0), .219f, .278f, 6, P(0, .9f, -1));
            d.Head.Ellipsoid("slate", P(0, -.021f, .229f), P(.3f, .214f, .182f), 7, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Head.Ellipsoid("glint", P(.119f * s, 0, .398f), P(.046f, .083f, .042f), 5, 4);
                var arm = s < 0 ? d.WingL : d.WingR;
                arm.Ellipsoid("accent", P(.251f * s, 0, 0), P(.119f, .156f, .132f), 6, 4);
                arm.Cone("main", P(.251f * s, 0, -.04f), .104f, .39f, 5, P(.31f * s, .17f, -1));
            }
            d.Tail.Segment("main", V3.Zero, P(0, -.154f, -.17f), .213f, .119f, 6);
            d.Tail.Cone("accent", P(0, -.154f, -.17f), .124f, .413f, 5, P(0, .17f, -1));
            return d;
        }
    }
}
#endif
