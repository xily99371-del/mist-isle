using System;
using System.Collections.Generic;
using MistIsle.World;

namespace MistIsle.Runtime
{
    /// <summary>Authored chapter dialogue. Callers own progression, once-only flags and world changes.</summary>
    public static class DesignPackNarrative
    {
        internal const string HomecomingReply = "chapter:reply-sent";
        internal const string LighthouseEastLookout = DesignPackLighthouseGeometry.EastLookout;
        internal const string LighthouseForecourt = "M04_LIGHTHOUSE_FORECOURT";
        internal const string LighthouseUpperCache = DesignPackLighthouseGeometry.UpperCache;
        internal const string CampShellSign = "M00_SHELL_PATH_SIGN";
        internal const string CampBerrySpot = "小院西南边靠篝火一侧的粉花灌木";
        internal const string CampDewSpot = "小院南边略偏东的蓝花";
        internal const string TidewindForkSign = "M01_BRIDGE_FORK_SIGN";
        internal const string TidewindHeadwaterMark = DesignPackTidewindScene.HeadwaterMark;
        internal const string ForestSouthEntry = "M02_SOUTH_ENTRY";
        internal const string ForestWaterfallLookout = "M02_WATERFALL_LOOKOUT";
        internal const string ForestHiddenClearing = "M02_HIDDEN_CLEARING";
        internal const string ForestHiddenCache = "M02_HIDDEN_CACHE";
        internal const string WestSluiceTrialValve = "M03_SLUICE_WEST_VALVE";
        internal const string EastSluiceTrialValve = "M03_SLUICE_EAST_VALVE";

        public static OpeningStory CreateOpeningStory()
        {
            var story = OpeningStory.CreateDefault();
            Replace(story, "arrival",
                L("narrator", "小艇靠上了雾屿的栈桥。你怀里的求援航单已经被海风揉皱：‘雾封航路，补给船无法靠岸。请循旧灯塔寻营地。’外海驿站一直没有等到回执。"),
                L("traveler", "灯塔刚才还亮着……我想知道，发出求援的人现在怎么样了。既然到了，就把这趟路走下去。"),
                L("watcher", "栈桥那边的旅人！慢些走，湿木板可不认生。沿灯过来，屋前有干毛巾。"));
            Replace(story, "watcher",
                L("watcher", "我是 Watcher。先把手暖一暖，湿衣服可不能替你挡风。营地的人和伙伴累了，都会回来找我。"),
                L("traveler", "我在外海驿站看到了这张求援航单。没有回执，也没有船敢接近。我想来确认，能不能帮你们把归航线重新接上。"),
                L("watcher", "这确实是我们送出去的。补给迟迟不来，山里的采集路也断了。灯塔原本照看航路，如今却把整座岛藏进雾里。"),
                L("watcher", "你肯来，已经让这张纸有了回应。可别独自逞强。东边工作台前的拾光熟悉岛上的伙伴，先去认识她。归来的火，我替你们守着。"));
            Replace(story, "guide",
                L("shiguang", "我是拾光。你把那张求援带回来了？我正想知道，它究竟有没有走出这片雾。"),
                L("traveler", "它走出去了。接下来，我想试试能不能让人和船也走得出去。Watcher 说，你知道怎样在岛上旅行。"),
                L("shiguang", "先认识这三位吧。它们一直住在营地，会帮忙照看花草、水罐和旧导体。靠近听听它们的回应，再决定和谁结伴。"),
                L("shiguang", "愿意同行，才一起出发。路上的野生伙伴也一样；你可以了解它们、照顾它们，再问它们要不要加入。"));
            Replace(story, "gather",
                L("shiguang", "我想先请你和{partner}帮一位小家伙。潮风小径的木桥上游，有只潮壳蟹被旧渔线缠住了。我解开了线，可它还缩在溪边，不敢回水里。"),
                L("traveler", "归航的路，原来也包括这么小的一段。它受伤了吗？"),
                L("shiguang", "脚上擦破了一点，我们先带食物去。到" + CampBerrySpot + "采两份野莓，从"
                    + CampDewSpot + "取一份露水。看到「营地野莓」或「花叶露水」就按 E，采齐了回篝火做莓果团。"));
            Replace(story, "ingredients",
                L("shiguang", "材料够了。回篝火旁，用两份野莓和一份露水做莓果团吧。先让它闻到香味，知道我们愿意等它安静下来。"));
            Replace(story, "food-ready",
                L("shiguang", "闻起来很好！下次想补做莓果团，来我的工作台就行。我替你装了一枚共鸣捕获器。先看清它的伤势和回应，再决定怎样靠近。"),
                L("traveler", "{partner}，一起去看看那位溪边的朋友吧。"),
                L("shiguang", "从营地东口出去就是潮风小径。沿溪边的小路走，我会在前面等你；桥上游那片草地还湿，慢一些。"));
            Replace(story, "crab",
                L("narrator", "溪水绕过石块，一截解开的旧渔线躺在湿草间。潮壳蟹听见脚步，举起钳子，护住擦伤的脚。"),
                L("shiguang", "先别伸手。让{partner}轻轻牵制一下，等它不再乱撞，再递食物。它平静后，你也可以试着建立共鸣。"),
                L("traveler", "我们慢慢来。渔线已经解开了。你可以留在溪边，也可以跟我们去暖和的地方。"));
            Replace(story, "captured",
                L("narrator", "潮壳蟹放下钳子，试着碰了碰你的手。你后退一步，它便跟着{partner}走了一小段。"),
                L("shiguang", "它愿意跟来了。记住它刚才害怕的样子，也记住现在这份信任。遇见新的伙伴时，都给它们这样的时间。"),
                L("traveler", "那先回营地。你的脚，还有大家的体力，都该让 Watcher 看看。"));
            Replace(story, "report",
                L("watcher", "把它放到干净的垫子上吧。伤口不深，歇一会儿就好。你们把它带回来的这段路，我已经看见了。"),
                L("traveler", "我答应来回应求援，就不想只带一句‘岛还在雾里’回去。我想和伙伴们找回水路、采集路，还有能让船回来的灯光。"),
                L("shiguang", "潮风小径向北去辉光林地，向东去潮汐遗迹。北路指引记着露栗团鼠，遗迹前庭也留有踪迹。读过的线索可以按 J 在图鉴回看。"),
                L("watcher", "想在见守卫前练练手，可以让{partner}在小径北路的高草里试试技能。只要它出战，再赢一场或结识一位新伙伴，就能达到四级。你们攒下的亲密也够它进化了。"),
                L("traveler", "那就由我们自己选第一条路。每打开一段，都让需要它的人和伙伴也能回来。"),
                L("shiguang", "离开前记下篝火东边的巡路锚点吧。旧巡路员沿途留了几处石座，走到跟前点亮，就能从航图回去。需要补给，Watcher 和我都在营地。"),
                L("watcher", "路上采回来的材料，也可以到篝火自己搭配。试出新东西，就把用量记进手记，下次还能照着做。"),
                L("watcher", "西边补给铺收多余的材料，也卖莓果团和共鸣捕获器。储物棚后是伙伴中心。野莓可育苗，露水用来浇灌，花粉可用来训练，想歇歇的伙伴也能留下。"));
            return story;
        }

        public static StoryLine[] BeforeGuardian(string guardianId)
        {
            switch (guardianId)
            {
                case "glowglade-warden": return Lines(
                    L("narrator", "花冠鹿灵立在守卫台上，枝冠的微光落向身后的幼苗。它守住通往根系深处的路，没有离开半步。"),
                    L("traveler", "营地的人还在等这片林子的药草。我们想接回断开的路，也会替踩过的幼苗留出地方。"),
                    L("narrator", "鹿灵低下枝冠，森印的纹路亮了起来。它要确认，来者能在力量冲撞时仍护住同行者与脚下的生灵。"),
                    L("traveler", "伙伴们，照顾好彼此。让它看见，我们能担起这条路。"));
                case "tidal-warden": return Lines(
                    L("narrator", "断潮蟹王守在水道交汇处。潮水拍向它的甲壳，又退回浅湾；身后的石槽里，还留着幼小生灵归水的痕迹。"),
                    L("traveler", "关死水道，前庭会干涸；全部放开，潮水又会冲进栖地。我们想让水重新流动，也想留下安全的岸。"),
                    L("narrator", "蟹王叩响石台，水线越过了第一道刻度。等它压低双钳，下一阵浪就会打到所有出战伙伴。"),
                    L("traveler", "涨潮时先防御，护住彼此。等浪退下去，蟹王要重新站稳，我们就能从甲壳的缝隙回击。"));
                case "crystal-warden": return Lines(
                    L("narrator", "棱晶蛇王挡在晶簇档案馆的导能核心前。晶光沿守卫身侧折返，始终没有越过那道开裂的旧导槽。"),
                    L("traveler", "档案说，这些晶体把林地和水道的消息送往灯塔。它们现在只剩回声，外面的求援也得不到答复。"),
                    L("narrator", "晶面留住刚才的共鸣。重复打入相同属性，一部分光芒会沿着原来的棱角折开；换一种属性，才有新的去路。"),
                    L("traveler", "我们轮流用不同属性出手。需要停一拍，就防御、让晶光散开，再把下一击送进去。"));
                case "lighthouse-warden": return Lines(
                    L("narrator", "三处封印的回应抵达灯塔前庭。回响观测者从光环间现身；你曾在求援航单上描过的灯塔，此刻终于向你开口。"),
                    L("narrator", "‘根系、水路、晶能，三项见证有效。请求恢复航路者，请完成第四试炼：在灯芯的回响中，维持同伴间的联系。’"),
                    L("traveler", "我们带来的还有那张没有回执的求援。请你看看，岛上的生命正在怎样等待。"),
                    L("narrator", "观测者展开试炼的光环。它仍以守望者的身份，检验你们能否把三处守护的承诺带到最后。"));
                case "final-boss": return Lines(
                    L("narrator", "灯塔记录着第四试炼的通过，却没有把光转向外海。回响观测者的声音再次响起：‘航路风险仍未归零。保护协议继续执行：关闭航路，封存出入请求。’"),
                    L("traveler", "那张求援请你照亮归途。补给进不来，生灵回不了自己的水岸；把所有路关住，也会有人受伤。"),
                    L("narrator", "‘外部变化不可预测。封闭将避免新的离散。’灯芯把同一个结论送回所有导体，三枚封印的回应被压在轰鸣之下。"),
                    L("traveler", "如果灯声停了，我就叫你的名字。传说无焰灯芯会把那声呼唤送近一点。听见以后，由你决定。想继续走的话，就再回到我身边。"));
                default: return Array.Empty<StoryLine>();
            }
        }

        public static StoryLine[] AfterGuardian(string guardianId) => AfterGuardian(guardianId, false);

        internal static StoryLine[] AfterGuardian(string guardianId, bool twinCrossingOpen)
        {
            switch (guardianId)
            {
                case "glowglade-warden": return Lines(
                    L("narrator", "花冠鹿灵收起枝冠，将森印轻轻推向你。根系中的微光沿着圆台四周铺开，南边的枝栅让出了归路。"),
                    L("traveler", "我会告诉营地的人，这条路可以一起照看了。先沿圆庭东缘绕过鹿灵，再走南阶，经东岸林泉和根桥回来。"),
                    L("narrator", "古树环庭的森息药草也舒展开花穗。轻取花粉，草香能让受伤的伙伴缓一口气。萤火草甸北缘的苔径重新亮起来了，沿着它往西，护苗人的旧木牌还在等你。"));
                case "tidal-warden": return Lines(
                    L("narrator", twinCrossingOpen
                        ? "断潮蟹王交出潮印，西岸桥墩旁的水慢了下来。你望向两座圆庭之间的石桥，隔水看见东岸亮着的晶灯。"
                        : "断潮蟹王松开钳子，潮印在石槽里浮现。它让开一段水道，水声沿渠道传回前庭，浅湾里也重新有了来去的余地。"),
                    L("traveler", "小家伙们能顺水回去了。贝床露出来了，南阶下的低礁还留下脱落的珊瑚枝。各带一份回伙伴中心，也许能学一种护住同伴的办法。"),
                    L("narrator", twinCrossingOpen
                        ? "西岸的潮灯和东岸的晶灯照着同一条路。今后涨潮，巡守人也能从桥上把汛情送到对岸。蟹王守着回湾的小家伙，把潮印托给了你。"
                        : "潮印记录了另一种见证：保护可以给来往留出空间。蟹王继续照看潮头，把通行的承诺交给你们带向灯塔。"));
                case "crystal-warden": return Lines(
                    L("narrator", twinCrossingOpen
                        ? "棱晶蛇王交出晶印，爪尖的光落进东岸的石槽。你望向两座圆庭之间的石桥，西岸的潮灯正映在水里。"
                        : "棱晶蛇王收拢晶光，晶印在导槽上方凝聚。断续的脉冲终于沿正确的方向送出，旧档案的字迹在光中清晰起来。"),
                    L("traveler", "让林地和水道的声音也到灯塔去吧。只听自己的回声，就不知道还有谁在等。"
                        + "圆庭东侧的复明棱晶亮起来了，可以采些晶尘，带回伙伴中心练棱镜协练。"),
                    L("narrator", twinCrossingOpen
                        ? "两岸的灯影落在桥面上。以后档案馆再接到水位异报，巡守人就能踏过这座桥，亲眼看看对岸的潮汐。守卫留在这里，你们替它把消息带往灯塔。"
                        : "晶印留下传递的见证：网络恢复，是为了送达彼此的消息。守卫留下照看导能核心，你们带走它愿意向灯塔作出的回应。"));
                case "lighthouse-warden": return Lines(
                    L("narrator", "第四试炼结束，观测者记下你们在回响中维持的联系。第四枚封印亮起，通向最终战场的光环让开了。"),
                    L("traveler", "三处守护都回应了。请把航路的光也还给外面等待的船。"),
                    L("narrator", "‘试炼通过。重新计算保护条件。’观测者没有离去；灯芯深处，‘风险未归零’的旧结论仍在重复。"),
                    L("traveler", "原来你还没有听见那张求援。伙伴们，我们得继续走到灯前。"));
                case "final-boss": return Lines(
                    L("narrator", "轰鸣渐渐停下。根系、水路与晶体的回响重新分开，又彼此接续。观测者终于收到了那条一直被退回的请求：请照亮航路，让需要归来的人能够归来。"),
                    L("narrator", "‘封闭指令解除。保留航路预警；出发与返航，由同行者决定。’灯光转向外海，雾里露出一道可以辨认的航线。仍是那位观测者，重新接起了守望的职责。"),
                    L("traveler", "灯塔已经听见求援了。等回营地，我要把答复写进航单：灯会继续提醒风浪，也会为愿意回来的生命留着。"),
                    L("narrator", "最初的伙伴站到你身边，等你缓过气。那次倒下后的回应，没有替你们走完最后一步；是你再次作出指挥，它也再次选择与你并肩。"),
                    L("traveler", "辛苦了。下一段路，还是一起选吧。先回去让大家知道，我们都平安。"));
                default: return Array.Empty<StoryLine>();
            }
        }

        public static StoryLine[] Observe(string stablePoiId)
        {
            switch (stablePoiId)
            {
                case "M00_SPAWN_DOCK": return Lines(
                    L("narrator", "泊位的木牌还留着补给船的名字，下一次靠岸的日期却没有填上。栈桥尽头的灯，一直朝着海。"),
                    L("traveler", "求援上写的‘等船’，原来就是在这里。等我找到原因，再回来添一封回信。"));
                case "M00_CAMPFIRE": return Lines(
                    L("narrator", "火旁的空位没有写名字。采集的人、巡路的伙伴，回来后都能坐下。锅边记着莓果团和共鸣捕获器的配方。"),
                    L("traveler", "把吃的和工具准备好，再走远一点。也给回来的时候留个位置。"));
                case "M00_SUPPLY_SHOP": return Lines(
                    L("narrator", "货架上的食物按份装好，收购篮留给贝壳、花粉和晶尘。价牌上写着共鸣贝；岛上的人靠这些交换路上需要的东西。"),
                    L("traveler", "带回多余的材料，就能补上食物和工具。采集的时候，也要给下一位留一些。"));
                case "M00_TRAVELER_HUT":
                case "M00_HUT_JOURNAL": return Lines(
                    L("narrator", "你把求援航单摊在桌上，纸缝里掉出一颗海盐。旧航图里，林间药道、潮渠和档案馆的晶脉都连向灯塔。"),
                    L("traveler", "我来时只知道船不能靠岸。等找到知道这些路的人，就把他们的话写进空着的回执里。"));
                case "M00_REEF_CACHE": return Lines(
                    L("narrator", "箱子上有一圈晒干的盐。巡路人留了少量野莓和共鸣贝，供停在外礁等潮水的人应急。"));
                case "M00_WEST_LOOKOUT": return Lines(
                    L("narrator", "从坡顶能望见外礁之间细细的一道水路。潮涨时，礁尖刚好会沉进水下。"),
                    L("traveler", "那就是来时守望者在岸上举灯示意的地方。等灯塔亮了，夜里进湾的人也能早点认出这条路。"));
                case CampShellSign: return Lines(
                    L("narrator", "路牌低处刻着贝壳记号。沿右边浅沙往外走，有一小片低潮时露出的贝滩。"),
                    L("narrator", "拾光的补记：贝壳轻敲两下，等对方停下脚步，再让同行伙伴应一声。花粉能留下它们熟悉的气味。"),
                    L("traveler", "带一枚空贝壳和一份花粉回伙伴中心训练台，就能练习贝声安抚。住着小生灵的贝壳留在原处。"));
                case "M00_SHIGUANG_STATION": return Lines(
                    L("narrator", "拾光的笔记把野生伙伴的偏好记在前面，受惊时的动作记在后面。页边还有一行：‘留出退路，等它回应。’"),
                    L("traveler", "先观察，再靠近。它们愿意同行时，我也得学会照顾那份信任。"));
                case "M00_STORAGE": return Lines(
                    L("narrator", "储物棚旁留着清水与软垫，标签记录的是伙伴的名字和照料习惯。Watcher 会照看暂时休息的伙伴，等你来接。"));
                case "M00_NOTICE": return Lines(
                    L("narrator", "告示板上压着几张仍未撤下的便笺：林间药草运不回来，旧水道失去潮声，灯塔收不到沿路的回报。"),
                    L("traveler", "这些不是三张互不相干的委托。树根、水路、晶体原本连在一起，营地正在等它们重新回应。"));
                case "M00_GATHER_SHELL": return Lines(
                    L("narrator", "海岸退下来的空贝壳，在湿沙上留下小小的凹痕。营地会收购完整的空壳；仍住着生灵的那几只，留在原处。"));
                case "M01_WEST_ENTRY": return Lines(
                    L("narrator", "营地的火光还在身后。小径沿溪流向前，路牌同时指向北面的林地与东面的遗迹。"));
                case "M01_BRIDGE": return Lines(
                    L("narrator", "木桥的栏杆上有新的修补痕迹。它连接采集的人、来去的伙伴和回营的路，每一块木板都被认真照看。"),
                    L("traveler", "灯塔的光要照很远，脚下这座桥也一样要有人修。先把能做的小事接起来。"));
                case TidewindForkSign: return Lines(
                    L("narrator", "树纹牌指向溪岸。沿水往北，走到北林门就进辉光林地。拱门牌指向坡脚的宽路，顺着往东能到潮汐遗迹。"),
                    L("traveler", "坡上的灯通往瞭望高台。赶路的话，两条主路都能直接走。我先把这两个出口记进航图。"));
                case "M01_GATHER_MEADOW": return Lines(
                    L("narrator", "草甸里成熟的野莓低垂着，嫩叶下藏着露水。割断植株会让下一次采集落空，摘下成熟的部分就够了。"));
                case DesignPackTidewindGeometry.MeadowTrailSign: return Lines(
                    L("narrator", "短枝指着溪畔。守望者在背面刻了一行字：露水留在草叶背阴处，采完一株就绕开旁边的幼苗。"),
                    L("traveler", "沿小路往东，背风处的金黄草穗也熟了。带一粒潮风草籽和一滴露水回伙伴中心，正好试种一槽。"));
                case "M01_FOREST_SCOUT_SIGN": return Lines(
                    L("narrator", "北路指引写着：路牌东北的高草里有露栗团鼠，它喜欢莓果团。慢慢走进草丛，或靠近草丛按 E 查看。"),
                    L("traveler", "去古树环庭前，可以请苔藓系的伙伴同行。进了林地，从南入口往西找萤火草甸，也能遇到藤角鹿。"));
                case "M01_ENCOUNTER_GRASS": return Lines(
                    L("narrator", "高草晃了一下，又安静下来。里面的生灵也在观察你们；放慢脚步，能看清它是好奇还是紧张。"),
                    L("traveler", "先看看它的动作。愿意留下的，就慢慢认识；想离开的，也让它有路可走。"));
                case DesignPackTidewindGeometry.Lookout: return Lines(
                    L("narrator", "望远镜转向北边。沿溪流东岸可到辉光林地的北林门。水声最响处有条岔路，旧巡路队曾把水位刻在那里的石头上。"),
                    L("narrator", "望台东边的旧石阶绕过岩架，接回破拱前的遗迹路。巡路队曾从那里把两处的消息送往灯塔。先走哪条路，就先查那一带的信号。"),
                    L("traveler", "下望台沿坡脚往南，可以找到补给牌和露草。再顺着崖脚绕到溪边宝箱。我把绕路和两处待开捷径都记到航图上。"));
                case TidewindHeadwaterMark: return Lines(
                    L("narrator", "刻石上的两道浅痕记着枯水和涨水。两级瀑布合成一条溪，往下游流过木桥。石底还刻着一行字：溪心水急，请沿岸走。"),
                    L("traveler", "上面的水从林边流下来。沿这段小路往北，就能汇回北林门。进林地后，我想去古树环庭看看，那边的树根是否还能喝到水。"));
                case "M01_VINE_SHORTCUT": return Lines(
                    L("narrator", "伙伴把纠缠的藤条引向两旁。贴在藤上的新芽还在，中间露出采集者原来踩出的小路。"),
                    L("traveler", "从这里往南就是野莓草甸，回营补给时可以少绕一个坡。"));
                case "M01_ROCK_SHORTCUT": return Lines(
                    L("narrator", "伙伴贴着石缝发出一阵短促的晶鸣，松动的碎块滑向两边，压在下面的旧台阶重新露出来。"),
                    L("traveler", "这是巡路队搬补给的旧石阶。现在可以直接下到溪边宝箱，石阶旁也露出了一点晶屑。采完过些时候还可以再来。"));
                case "M01_TREASURE": return Lines(
                    L("narrator", "溪边的旧物资箱里夹着防潮纸条：‘留给下一支巡路队。回来时，记得补上还能用的东西。’"));
                case "M01_NORTH_EXIT": return Lines(
                    L("narrator", "路牌的叶纹指向辉光林地。背面补着一句：‘找花冠鹿灵之前，请看一眼古树脚下的幼苗。’"));
                case "M01_EAST_EXIT": return Lines(
                    L("narrator", "东行石牌刻着两道纹路，一道随潮，一道折光。潮汐神殿与晶簇档案馆，都能从遗迹前庭抵达。"));
                case ForestSouthEntry: return Lines(
                    L("narrator", "门边巡路牌写着，上石阶往西可到萤火草甸，东缘花粉熟了就能采。沿石路往北是古树环庭。草甸北缘的苔痕，在树林里还延续了一段。"),
                    L("traveler", "藤角鹿常在草甸深处活动，喜欢莓果团。若它愿意同行，就能帮忙接根桥。已经有懂根系的伙伴，也可以直走古树。我把岔口记进航图。"));
                case "M02_FIREFLY_MEADOW": return Lines(
                    L("narrator", "萤火落在草尖，不时聚向开花的地方。采集者留下的空篮边，还有野生伙伴踩出的小道。"),
                    L("traveler", "这里也有人和伙伴一起走过。先别碰那些没有成熟的花。"));
                case "M02_ANCIENT_GROVE": return Lines(
                    L("narrator", "古树的石刻画着根系怎样给幼苗送水。浅浅的一行刻字绕开断根：‘有一年守灯人失了光，便叫同行伙伴的名字。黑暗里，伙伴身上亮起了一层从没见过的光。’"),
                    L("traveler", "根桥是这张网的一部分。看看伙伴能怎样帮它重新接续，再去请求守卫。"));
                case "M02_ROOT_BRIDGE": return Lines(
                    L("narrator", "伙伴的回应顺着根系传开，枝根重新接住两岸。过桥沿小路往东南走，泉边的露草挂着新凝的露水。"),
                    L("traveler", "古树西侧的根也接上了，沿斜坡能抄近路到瀑布观景台。要去见守卫，就走古树北边的石阶。"));
                case ForestWaterfallLookout: return ForestWaterfallNotes(false);
                case GameSession.ForestNurseryClue: return Lines(
                    L("narrator", "花圃已经返青。护苗人把笔记藏在木牌背面。用两份花粉和一份露水育苗。等森息药草长好，照料它的伙伴可以留下一份新的花粉，作下次的种子。"),
                    L("traveler", "我会把方法带回海岸伙伴中心，东岸泉边的露水正好用得上。笔记还记着守灯人的话，种子有自己的时候，同行的伙伴也有。"));
                case ForestHiddenClearing: return Lines(
                    L("narrator", "苔径尽头有一块干着的花圃。旧木牌正面写着：‘给受伤的伙伴留一份，也给明年留一份。灯芯还未点火时，叫一声它的名字，等它自己回应。’"),
                    L("traveler", "苗床还没返青，木牌背后的字被枯藤挡住了。先把这处花圃记进航图。"));
                case ForestHiddenCache: return Lines(
                    L("narrator", "箱里的捕获器包着软布，花粉已经晒干。巡路人把它们留在这里，供照料走失伙伴的人取用。"),
                    L("traveler", "那就替下一个来的人护好花圃。沿原先的小道走，脚下的嫩芽不会被踩到。"));
                case "M02_SEAL_GATE": return Lines(
                    L("narrator", "相互托住的枝叶亮了起来。门后的圆台上，花冠鹿灵正守着刚萌芽的一圈幼苗。"),
                    L("traveler", "我们已经把水送回来了。继续走，让它亲眼看看是谁修好的。"));
                case "M02_GUARDIAN": return BeforeGuardian("glowglade-warden");
                case "M02_CHEST": return Lines(
                    L("narrator", "古树旁的箱盖没有上锁，封条却仔细护着里面的物资。纸条上的字被水晕开了，只剩‘雨后巡路’四个字。"),
                    L("traveler", "带上路上需要的，再把能通行的消息带回去。"));
                case DesignPackRuinsGeometry.ArrivalSurvey: return Lines(
                    L("narrator", "沿海贝路标向北上阶，是潮汐神殿。循紫晶路标向东南，过南石桥就能去晶簇档案馆。两翼可以任选先后。"),
                    L("traveler", "西桥头下方是旧巡路补给箱。过桥后走断拱的门洞，再向东。前庭东北的石窝有晶角蜗牛。我把分岔抄进航图。"));
                case DesignPackRuinsGeometry.ArrivalSnailSign: return Lines(
                    L("narrator", "木牌指向东北几步外、长着两簇石英的岩脚。晶角蜗牛会在这里晒壳，喜欢莓果团。靠近按 E，可以停下来观察它。"),
                    L("traveler", "晶能系伙伴能接通档案馆的导能机关。要是它今天躲起来了，先去看看前庭，过一会儿再回来。"));
                case "M03_TIDE_TEMPLE": return Lines(
                    L("narrator", "神殿的水位尺旁刻着三种走水方式：西槽直泄，东槽回蓄，中槽分流。下面是巡路人的提醒：‘留浅湾的缓水，也留出浮台的靠泊线。’"),
                    L("traveler", "北端的潮藻可以剪给同行伙伴吃。神殿里有水位刻度，石阶东边可以试阀。水路恢复后，从西码头乘浮台去见蟹王。"),
                    L("narrator", "水位尺下的草图画了三位浅湾住客。缓水边会遇见潮泡海獭，露芽绵羊和晶角蜗牛喜欢背风的石阶。旅人把三处踪迹记进图鉴。"));
                case "M03_CISTERN_RECORD": return Lines(
                    L("narrator", "西槽直泄会冲过浅湾贝床，东槽蓄水会淹过浮台的靠泊线。要把急流分进中间的深槽，把缓水留给浅湾。正式开闸还得请懂潮水的伙伴帮忙。"),
                    L("traveler", "水位尺还画着巡路人面向浪头的站法。等浪退了才起身，是为了让岸上的人和水里的伙伴都能安稳通过。"));
                case WestSluiceTrialValve: return SluiceTrialValveNotes(true, false);
                case EastSluiceTrialValve: return SluiceTrialValveNotes(false, false);
                case DesignPackRuinsInterior.ReadingLedger: return Lines(
                    L("narrator", "西架的册子收着各段水道的巡路日志。这张桌子留给来抄航单的人，借阅簿上还有几个未划掉的名字。"),
                    L("traveler", "借阅簿最后写着：导能图原件与返航记录都存放在楼上的总索引。我要去那里查。"));
                case DesignPackRuinsInterior.SpecimenLabel: return Lines(
                    L("narrator", "东架的晶样按回声强弱归存。旧标签画着两道颜色不同的晶光：同一道光会折回，换一种光接力，就能在守卫的硬壳上照出缝隙。守灯人也用它让水上中继听清求援。"),
                    L("traveler", "海上还有船在等回应。先记下这个办法，带两份晶尘回伙伴中心练习。下次遇到守卫，我们就能接住彼此的招式。"));
                case "M03_INDEX_RECORD": return Lines(
                    L("narrator", "总索引后夹着一本古守灯簿。导能图里的书卷纹接馆内回路，浪纹接潮位尺，双棱纹沿东侧回廊接晶桥。翻到末页，三枚印记围着灯塔广场的一格暗槽。"),
                    L("narrator", "题记写着：‘三印归位，暗槽会交出无焰灯芯。灯塔静下来时，灯芯能传出同行者的呼唤。伙伴若愿意以新的形态回应，守灯人称那一刻为超进化。’"));
                case "M03_WATER_CHANNEL": return Lines(
                    L("narrator", "潮汐伙伴转动了中央分流闸。急流沿深槽退去，西侧浅湾仍有缓水，东边的浮台降到靠泊刻度，渠底石阶露了出来。"),
                    L("traveler", "闸道中段的台阶通往贝屑。沿东南石路到西码头，可以乘浮台去见蟹王。浮台若在对岸，靠近石柱按 E 召回，等它靠岸再按 E 登台。"));
                case "M03_FLOATING_PLATFORMS": return Lines(
                    L("narrator", "平台边缘刻着随着水位移动的标记。旧巡检记录说：‘岸可以固定，潮水不行。让通道随着它调整。’"),
                    L("traveler", "回来的路也要记住。水在变化，我们就留心它的节奏。"));
                case "M03_TIDE_GUARDIAN": return BeforeGuardian("tidal-warden");
                case "M03_CRYSTAL_ARCHIVE": return Lines(
                    L("narrator", "档案残页：‘灯塔接收根系、水道与各巡路站的回报，给出航路预警。遇险者仍保有请求援助与返航的权利。’\n残页旁写着：‘沿南侧晶簇缓步，常能碰见野生伙伴。进馆请走北侧石路。’"),
                    L("narrator", "较新的记录却只有一行反复的批注：‘保护条件不满足，出入请求暂缓。’回执一直空着。页边记着：‘试送时看灯往哪走，要把求援送出馆，认准中央的双棱晶。’"),
                    L("traveler", "求援不是没有送到。它被当成了需要继续关门的理由。我们得把完整的消息送上去。"),
                    L("narrator", "南晶隙的巡查表记着三种新踪迹。暖石留有余烬小狐的爪印，风铃飞蛾在晶缝间穿行，礁岩石龟等退潮才登岸。旅人把它们记进图鉴。"));
                case DesignPackRuinsGeometry.ConduitArchiveTrial: return ConduitTrialNotes(true, false);
                case DesignPackRuinsGeometry.ConduitTideTrial: return ConduitTrialNotes(false, false);
                case DesignPackRuinsGeometry.Conduit: return Lines(
                    L("narrator", "晶能伙伴扶稳了双棱晶。石台里的第一道光越过右侧试槽，向档案馆东面的回廊流去。"),
                    L("narrator", "东侧中继逐一接住来光，把林地与水道的回报送到北岸。弯道留下了能采的回路析晶。"),
                    L("traveler", "晶桥升起来了。绕东侧回廊走到桥头，把我们送出的回报带给棱晶蛇王。"));
                case "M03_CRYSTAL_GUARDIAN": return BeforeGuardian("crystal-warden");
                case "M03_CAUSEWAY_CACHE": return Lines(
                    L("narrator", "石桥下的旧巡路补给箱还封着。盖内写着：‘走南桥的请取所需，留一份给下一位。’"));
                case DesignPackRuinsGeometry.NorthPassRecord: return NorthPassNotes(null);
                case DesignPackLighthouseGeometry.SouthEntry: return Lines(
                    L("narrator", "穿过南门旧拱，沿石阶上行。第一处转角的西侧留着巡路补给。上面的岔口向西转是半山营地，沿主阶继续往上是共鸣广场。"),
                    L("traveler", "在半山的篝火旁休息能让伙伴恢复，也会登记败退时的落点。伙伴都准备好了，可以直去共鸣广场插印，把守卫的见证放进石槽。"));
                case "M04_ASCENT": return Lines(
                    L("narrator", "阶道边刻着灯塔最早的值守记录：‘记下风浪，照见归路。靠岸之后，继续听见岸上的人。’"),
                    L("traveler", "这本来就是它答应做的事。我们把那些一直没回音的话，带到它面前。"));
                case "M04_FORECOURT": return LighthouseWestInscription(false);
                case DesignPackLighthouseGeometry.WestRelay: return WestRelayNotes(false, false);
                case LighthouseEastLookout: return Lines(
                    L("narrator", "海雾漫过外礁，塔灯还没有回应。东崖上段的石阶断开，守灯人从前在这里等船借灯光辨认浅湾。"),
                    L("traveler", "守灯人在台西的栏脚边留过补给。我把位置记进航图，等灯塔点亮后，再回来看看归航的路。"));
                case "M04_CAMP": return Lines(
                    L("narrator", "半山营地还能挡住一阵山风。这里留着供巡检者休息的地方，也能整备食物与工具。"),
                    L("traveler", "先让伙伴歇好。前面的事需要大家一起面对，不能带着伤勉强往上走。"));
                case DesignPackLighthouseGeometry.Plaza: return Lines(
                    L("narrator", "晶印接上了森印和潮印。三道光在脚下合拢，暗格随之弹开，露出系着铜环的无焰灯芯。"),
                    L("traveler", "光绕过潮印柱，沿北阶到门前了。把灯芯和守护者的见证一起带上去，再听听身边的伙伴。"));
                case "M04_THREE_SEAL_GATE": return Lines(
                    L("narrator", "三印之门的纹路连成一线，通往灯塔前庭的道路让开了。印槽旁最后一行字是：‘见证有效，请接受守望者的最终核验。’"),
                    L("traveler", "门开了。还有观测者的第四试炼，我们一起去。"));
                case LighthouseForecourt: return LighthouseForecourtNotes(false, false);
                case "M04_FINAL_ARENA": return Lines(
                    L("narrator", "灯芯的声音在最终战场上回旋，几乎盖过了身边的脚步。最初的伙伴仍贴近你的身侧，等你看向它。"),
                    L("traveler", "无论它的回响多响，我都会听你的回应。准备好了，我们就一起往前。"));
                case "M04_BOSS": return BeforeGuardian("final-boss");
                default: return Array.Empty<StoryLine>();
            }
        }

        public static StoryLine[] Observe(string stablePoiId, SealProgression seals, bool completed, bool replySent = false,
            bool westRelayRestored = false, bool upperCacheTaken = false)
        {
            if (stablePoiId == "M00_NOTICE") return Notice(seals, completed, replySent);
            if (stablePoiId == DesignPackRuinsGeometry.NorthPassRecord) return NorthPassNotes(seals);
            if (stablePoiId == LighthouseForecourt) return LighthouseForecourtNotes(completed, upperCacheTaken);
            if (stablePoiId == "M04_FORECOURT" && westRelayRestored) return LighthouseWestInscription(true);
            if (stablePoiId == DesignPackLighthouseGeometry.WestRelay) return WestRelayNotes(completed, replySent);
            if (stablePoiId == HomecomingReply) return Lines(
                L("narrator", "你摊开从外海带来的求援航单。纸上还有盐渍，回执一栏空着。你记下从受伤的潮壳蟹到四位守护者的回应，也写下同行伙伴的名字。"),
                L("traveler", "致外海驿站：灯塔恢复了航路预警，浅湾可以靠岸。若还有大浪，请在外礁等候灯号。"
                    + (westRelayRestored ? "西廊找回了你们三次呼叫的记录。谢谢你们一直等着答复。" : "雾屿的人和伙伴在这里等你们。")),
                L("narrator", "你对照窗边航图上的联络刻度，让灯塔把回执转成灯号。过了一会儿，外海驿站回信：‘收讫。下一班补给船会循浅湾信标入港。’"));
            if (stablePoiId == "M00_HUT_JOURNAL")
            {
                if (completed && replySent) return Lines(
                    L("narrator", "回执旁添了一行外海驿站的回信：‘收讫。下一班补给船会循浅湾信标入港。’同行伙伴和守护者的名字仍留在纸上。"),
                    L("traveler", westRelayRestored
                        ? "我把西廊找回的三次呼叫抄进了航单的纸本副页。等待答复的人，也该在岛上留有姓名。"
                        : "来时我带着一张没有答复的航单。现在，岛外的人知道该往哪儿回来了。"));
                if (seals != null && seals.Count > 0)
                {
                    var notes = new List<StoryLine> {
                        L("narrator", "你在旧航图边补写巡路记录，给已经重新回应的地方留了一盏小灯。")
                    };
                    if (seals.HasSeal("glowglade-warden"))
                        notes.Add(L("traveler", "林地的根桥已接好。取药的人走南阶回来，把幼苗留在原地。"));
                    if (seals.HasSeal("tidal-warden"))
                        notes.Add(L("traveler", "潮渠把急水引走了。浮台经过浅湾时，先等小生灵游过去。"));
                    if (seals.HasSeal("crystal-warden"))
                        notes.Add(L("traveler", "档案馆能向外传信了。我把联络刻度抄进回执，免得下一班巡路人靠猜。"));
                    if (westRelayRestored)
                        notes.Add(L("traveler", "西廊补记，外礁船队连叫三次，仍有人留在浮标外等答复。等灯塔回应，一定让他们知道。"));
                    return notes.ToArray();
                }
            }
            if (stablePoiId == "M02_SEAL_GATE" && seals != null && seals.HasSeal("glowglade-warden"))
                return Lines(L("narrator", "石门的根仍在送水。穿过圆台往南，经过打开的枝栅，就能从林谷绕回古树。"));
            if (stablePoiId == LighthouseEastLookout && completed)
                return Lines(
                    L("narrator", "灯束越过东崖的瀑布，照见外礁和浅湾之间的航路。回程灯顺着重新接合的石阶亮起来，往下就能回南入口。"),
                    L("traveler", "现在船能看清从哪里靠岸了。台西栏脚边的补给箱也记到了航图，后来的人还找得到这里。"));
            if (stablePoiId == "M04_RETURN_SIGN")
                return Lines(L("narrator", completed
                    ? "东阶重新接合了。顺着石阶和暖灯往下走，可以绕过共鸣广场，回到前庭回廊与南入口。"
                    : "东阶的接合处被锁住了。值守记录说，只有灯火回应岛上的请求，回程阶梯才会重新靠合。"));
            return Observe(stablePoiId);
        }

        private static StoryLine[] LighthouseForecourtNotes(bool completed, bool upperCacheTaken) => Lines(
            L("narrator", "前庭的光环映出三枚封印。石刻记着观测者核验同行者的规矩，末尾另有一行小字：“换班时，请把旧灯具收在前庭东侧石台的箱子里。”"),
            L("traveler", (upperCacheTaken ? "箱里的守灯人遗物已经收好了。" : "我把遗物箱的位置记在航图上了。")
                + (completed ? "带它回去，也让下一班人知道谁守过这盏灯。" : "一路上都有人替我们守住来路。现在轮到我们把承诺带过去了。")));

        private static StoryLine[] NorthPassNotes(SealProgression seals)
        {
            var missing = new List<string>(3);
            if (seals?.HasSeal("glowglade-warden") != true) missing.Add("森印");
            if (seals?.HasSeal("tidal-warden") != true) missing.Add("潮印");
            if (seals?.HasSeal("crystal-warden") != true) missing.Add("晶印");
            string status = missing.Count == 0 ? "三盏验印灯已经亮齐，去灯塔岛的路通了。"
                : "北门还缺" + string.Join("、", missing) + "。";
            return Lines(
                L("narrator", "北门只核验守卫已经授予的三印。" + status),
                L("traveler", "把各处的见证带过北门。进岛后到共鸣广场插印，才会开启通往灯塔前庭的门。"));
        }

        internal static StoryLine[] RootBridgeWake() => Lines(
            L("narrator", "伙伴的回应顺着根脉传入峡谷。两岸的根须沿岩肩伸出，在流水上方逐渐接近。"),
            L("traveler", "桥通了。过桥往东南走，可以到泉边采露水。古树西侧的瀑布近路也接上了，去找守卫就沿北阶向上。"));

        internal static StoryLine[] ForestReturnWake() => Lines(
            L("narrator", "花冠鹿灵收起枝冠，把森印交给你。微光循着根脉抵达南阶，紧扣石坎的枝栅缓缓松开。"),
            L("traveler", "是给我们留的归路。绕过圆庭东侧，沿新亮起的灯下到林泉，再走根桥回去。"),
            L("narrator", "泉边可以取露。古树旁的森息药草也重新舒展，草香能照料受伤的伙伴。想去看返青的花圃，可到萤火草甸北缘找护苗人的木牌。"));

        internal static StoryLine[] ForestWaterfallNotes(bool shortcutOpen) => Lines(
            L("narrator", "瀑布的水沿潮风小径流向海边。巡路人刻下提醒：‘水声变小时，先看上游的根。’"),
            L("traveler", (shortcutOpen ? "沿东侧新根径就能回古树。" : "东侧根径还断着，回去要走西崖石阶。")
                + "栏边可采两份花粉和一份孢粉。两份花粉加一份露水，正好播一槽森息药草。"),
            L("narrator", "栏杆上有拾光的配方。孢粉、野莓、露水各一份。\n在工作台做成雾孢莓团，野生伙伴吃下后会放松些。"));

        internal static StoryLine[] SluiceTrialValveNotes(bool west, bool sluiceOpen)
        {
            if (west)
                return Lines(L("narrator", sluiceOpen
                    ? "西侧直泄阀锁在关闭刻度。分流留下了浅湾的缓水，贝床和幼生都安全。"
                    : "西槽的一股试水冲向浅湾，越过贝床的刻线。急水会冲散幼生，试阀随即回位。"));
            return Lines(L("narrator", sluiceOpen
                ? "东侧回蓄阀锁在关闭刻度。水线已回到码头的靠泊刻度，浮台可以正常停靠。"
                : "试水积在东槽，转眼高过浮台的靠泊线。涨到这里就无法贴岸，试阀随即回位。"));
        }

        internal static StoryLine[] ConduitTrialNotes(bool archiveBranch, bool powered)
        {
            if (powered) return Lines(L("narrator", "支槽的试针已经归位。主路的灯沿着东侧回廊接到晶桥，馆内和潮位尺仍各走自己的回路。"));
            return Lines(L("narrator", archiveBranch
                ? "书卷纹暂时亮了，晶光在馆内折回来。这个回路能校对档案，却送不出一封求援。"
                : "浪纹下的潮位尺跳了一格，晶光随即停住。它能报出潮高，但传不到桥北。"));
        }

        private static StoryLine[] LighthouseWestInscription(bool relayRestored) => Lines(
            L("narrator", "前庭回廊陈列着旧航路铭文。保护协议最初要求听取各地回报。后来，‘暂缓出入’的批注越来越密，回报却越来越少。顺着铜边短阶可从西口进广场，灯号指向广场以东的瞭望台。"),
            L("traveler", relayRestored
                ? "路一关，送消息的人也回不来了。现在西廊的灯又亮了，那三次呼叫终于能从铜槽里读出来。"
                : "路一关，送消息的人也回不来了。东面几步的西廊回讯标缺了一份晶尘。照这个刻度接回讯标，也许还能读到当年留在里面的话。靠海那一跨拱廊有旧补给箱。"));

        private static StoryLine[] WestRelayNotes(bool completed, bool replySent) => Lines(
            L("narrator", "西廊的灯亮着。铜槽里留下三次来自外礁的呼叫，每次都被灯塔答以‘暂缓通行’。第三封末尾写着，船仍在浮标外，等岸上的人答话。"),
            L("traveler", replySent ? "回执已经寄出了。回小屋时，我会把这三次呼叫补进留下的纸本副页。"
                : completed ? "灯塔恢复了。写回执时，把这三次呼叫也告诉外海驿站，让等过的人知道岛上记得。"
                : "原来船没有离开。我先把三次呼叫抄在航单上，等灯塔重新点亮，再给外海驿站答复。"));

        /// <summary>The board reports changes the player has actually earned, in either branch order.</summary>
        public static StoryLine[] Notice(SealProgression seals, bool completed, bool replySent = false)
        {
            if (completed)
            {
                if (replySent) return Lines(
                    L("narrator", "告示板贴出外海驿站的确认回信。下一班补给船会循浅湾信标入港，Watcher 在下方添了明天的风浪提醒。"));
                return Lines(
                    L("narrator", "新抄的潮汐表压着旧便笺：灯塔已经点亮，港口可以接收补给。待寄的求援回执还在北侧旅人小屋的桌上。"));
            }
            bool forest = seals != null && seals.HasSeal("glowglade-warden");
            bool tide = seals != null && seals.HasSeal("tidal-warden");
            bool crystal = seals != null && seals.HasSeal("crystal-warden");
            var pages = new List<StoryLine> {
                L("narrator", forest ? "采药便笺补上了新字：‘古树根桥恢复，森息药草重新开花。采集请留根，往返时绕开幼苗。’"
                    : "采药便笺仍压在板上：‘林间采集路失修，请带熟悉根系的伙伴查看古树环庭。’"),
                L("narrator", tide ? "水路便笺已改为：‘渠道恢复调节，浅湾留出了缓流。通行时留意潮头，也给水里的生命留路。’"
                    : "旧水道的回报仍未更新：‘浅湾失去连续的潮声，需要巡看神殿渠道。’"),
                L("narrator", crystal ? "导能便笺记下了新脉冲：‘晶簇档案馆重新送出回报。请继续检查灯塔是否确认收讫。’"
                    : "导能便笺留着一栏空白：‘灯塔收不到沿路回报，请查看晶簇档案馆与旧导槽。’")
            };
            pages.Add(L("traveler", forest && tide && crystal
                ? "三处都重新回应了。现在得把复航的请求送到灯前，让这张航单真正收到回答。"
                : "每补上一条回报，等待就少了一处。剩下的路，我和伙伴们接着走。"));
            return pages.ToArray();
        }

        /// <summary>Reactions to the carried seals; these pages never award or repeat progression rewards.</summary>
        public static StoryLine[] ReturnToCamp(string actorId, SealProgression seals, bool completed, bool replySent = false)
        {
            bool watcher = actorId == "watcher";
            if (completed)
            {
                if (watcher) return Lines(
                    L("watcher", replySent
                        ? "外海驿站已经收到回执。等补给船靠岸，我会把你的名字和伙伴们的名字一起告诉他们。先让我照看一下受伤的伙伴吧。"
                        : "你们平安回来了。待寄的回执还在北侧旅人小屋。写好后用窗边航图的联络刻度，把消息传给外海驿站。累了的话，先到我这里歇一歇。"));
                return Lines(
                    L("shiguang", replySent
                        ? "外海已经听到回信了。下一段路想去哪儿，就和伙伴们一起选吧。遇到新朋友，记得先观察它的回应。"
                        : "写回执时，也记下那只潮壳蟹走过的第一段路吧。对等着回家的人来说，灯照亮的就是这样一段一段的路。"));
            }
            var pages = new List<StoryLine>();
            if (seals != null && seals.HasSeal("glowglade-warden")) pages.Add(watcher
                ? L("watcher", "森印也跟着你们回来了。古树脚下重新开花的消息，我会写到采药便笺上。采集的人能回林子，也要一起留住那些幼苗。")
                : L("shiguang", "花冠鹿灵认可你们了？下次经过古树，看看新开的森息药草吧。花粉能补上捕获器的材料，草香也能让受伤的伙伴缓一口气。"));
            if (seals != null && seals.HasSeal("tidal-warden")) pages.Add(watcher
                ? L("watcher", "潮印的纹路很安稳。能调节的水道，比一味堵住潮水更能照顾浅湾。这个回报也该让等水的人知道。")
                : L("shiguang", "蟹王把潮印交给你们了。那只小潮壳蟹如果回去看看，也能认出更平缓的岸了。保护它们，确实得给来往留地方。"));
            if (seals != null && seals.HasSeal("crystal-warden")) pages.Add(watcher
                ? L("watcher", "晶印已经亮起来，沿路的回报也终于有机会送出去。等灯塔回应了，我们就把最早那张求援补上回执。")
                : L("shiguang", "档案馆的导槽接上了。林地和水道不用各说各的话，灯塔也该听见完整的岛了。你们把这份请求继续带上去吧。"));
            if (pages.Count == 0) pages.Add(watcher
                ? L("watcher", "回来就好。林地与遗迹都在等巡路的消息，先后由你们选。需要补给先在营地备齐，受了伤就回来找我。")
                : L("shiguang", "潮风小径向北是林地，向东是遗迹。先去感兴趣的地方，看看当地需要怎样的伙伴；缺少帮手，也可以回来整理队伍。"));
            pages.Add(watcher
                ? L("watcher", "先让伙伴们歇一歇吧。恢复、整理旅队或寄养，都交给我。")
                : L("shiguang", "旅队可以带六位伙伴，三位同时出战。留出不同伙伴的位置，新的路就会多一些；不急着用捕获器，食物和耐心也能建立信任。"));
            return pages.ToArray();
        }

        public static string ChapterObjective(SealProgression seals, bool completed)
        {
            if (completed) return "航路已重新点亮：自由探索、照料伙伴，把归来的消息带回营地。";
            bool forest = seals != null && seals.HasSeal("glowglade-warden");
            bool tide = seals != null && seals.HasSeal("tidal-warden");
            bool crystal = seals != null && seals.HasSeal("crystal-warden");
            if (!forest && !tide && !crystal) return "从潮风小径出发：林地与遗迹任选，寻访根系、水路和晶能的守护。";
            if (forest && tide && crystal)
                return seals.HasSeal("lighthouse-warden")
                    ? "四印已齐：前往灯塔最终战场，让归航的请求得到回应。"
                    : "三处守护已回应：经遗迹北口前往灯塔，完成观测者的第四试炼。";
            var missing = new List<string>();
            if (!forest) missing.Add("林地森印");
            if (!tide) missing.Add("神殿潮印");
            if (!crystal) missing.Add("档案馆晶印");
            return "继续接回失联的航路：寻访" + string.Join("、", missing) + "，先后由你决定。";
        }

        private static StoryLine L(string speaker, string text) => new StoryLine(speaker, text);
        private static StoryLine[] Lines(params StoryLine[] lines) => lines;
        private static void Replace(OpeningStory story, string beatId, params StoryLine[] lines)
        {
            foreach (var beat in story.beats)
                if (beat.id == beatId) { beat.lines = lines; return; }
            throw new InvalidOperationException("Required opening beat is missing: " + beatId);
        }
    }
}
