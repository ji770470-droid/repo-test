using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

public static class TTSPronunciation
{
	private struct PhonemeRule
	{
		public string letters;

		public string phonemes;

		public char contextBefore;

		public char contextAfter;

		public PhonemeRule(string _letters, string _phonemes, char _contextBefore = ' ', char _contextAfter = ' ')
		{
			letters = _letters;
			phonemes = _phonemes;
			contextBefore = _contextBefore;
			contextAfter = _contextAfter;
		}
	}

	private enum StressRule
	{
		None = 0,
		First = 1,
		Penultimate = 2,
		Final = 3,
		Spanish = 4,
		Portuguese = 5,
		Italian = 6
	}

	private class LanguageRuleSet
	{
		public PhonemeRule[] rules;

		public string vowels;

		public string frontVowels;

		public Dictionary<string, string> wordExceptions;

		public Func<int, List<string>> numberWords;

		public StressRule stress;

		public Dictionary<string, int> wordStress;

		public bool reduceUnstressedO;
	}

	private static Dictionary<string, LanguageRuleSet> languages;

	private static Dictionary<char, string> kanaSyllables;

	private static Dictionary<string, string> kanaDigraphs;

	private static Dictionary<string, HashSet<string>> detectionWords;

	private static Dictionary<char, string> detectionStrongLetters;

	private static Dictionary<char, string[]> detectionWeakLetters;

	private static readonly Dictionary<string, int> koreanCompoundBoundaries = new Dictionary<string, int>
	{
		{ "물약", 1 },
		{ "알약", 1 },
		{ "서울역", 2 },
		{ "색연필", 1 },
		{ "꽃잎", 1 },
		{ "솜이불", 1 },
		{ "담요", 1 },
		{ "한여름", 1 },
		{ "늦여름", 1 },
		{ "막일", 1 },
		{ "밭일", 1 },
		{ "맨입", 1 }
	};

	private static readonly Dictionary<string, string> chineseReadings = ReadingTable("年=njen^2;|之=dZ@^1;|而=Ar^2;|与=jU^3;|與=jU^3;|作=dzwo^4;|于=jU^2;|於=jU^2;|及=dZI^2;|工=gUN^1;|法=fA^3;|主=dZU^3;|然=ZAn^2;|者=dZ@^3;|理=lI^3;|其=tShI^2;|此=tsh@^3;|且=tShje^3;|并=bIN^4;|並=bIN^4;|另=lIN^4;|各=g@^4;|几=dZI^3;|幾=dZI^3;|些=Sje^1;|仍=ZeN^2;|却=tShjwe^4;|卻=tShjwe^4;|呀=jA^5;|喂=weI^4;|哇=wA^5;|牠=thA^1;|妳=nI^3;|爸=bA^4;|兄=SjUN^1;|亲=tShIn^1;|親=tShIn^1;|童=thUN^2;|孩=haI^2;|儿=Ar^2;|兒=Ar^2;|女=njU^3;|男=nAn^2;|岁=sweI^4;|歲=sweI^4;|周=dZ@U^1;|週=dZ@U^1;|季=dZI^4;|夜=je^4;|久=dZj@U^3;|半=bAn^4;|刻=kh@^4;|刚=gAN^1;|剛=gAN^1;|先=Sjen^1;|总=dzUN^3;|總=dzUN^3;|双=SwAN^1;|雙=SwAN^1;|单=dAn^1;|單=dAn^1;|份=fen^4;|件=dZjen^4;|块=khwaI^4;|塊=khwaI^4;|位=weI^4;|辆=ljAN^4;|輛=ljAN^4;|斤=dZIn^1;|克=kh@^4;|段=dwan^4;|页=je^4;|頁=je^4;|节=dZje^2;|節=dZje^2;|加=dZjA^1;|减=dZjen^3;|減=dZjen^3;|乘=tSheN^2;|除=tShU^2;|度=dU^4;|算=swAn^4;|直=dZ@^2;|窄=dZaI^3;|厚=h@U^4;|弱=Zwo^4;|净=dZIN^4;|淨=dZIN^4;|甜=thjen^2;|酸=swAn^1;|苦=khU^3;|辣=lA^4;|饿=@^4;|餓=@^4;|饱=bAU^3;|飽=bAU^3;|渴=kh@^3;|困=khwen^4;|累=leI^4;|晴=tShIN^2;|阴=In^1;|陰=In^1;|暖=nwan^3;|凉=ljAN^2;|涼=ljAN^2;|雷=leI^2;|雾=wU^4;|霧=wU^4;|裤=khU^4;|褲=khU^4;|裙=tShjUn^2;|袜=wA^4;|襪=wA^4;|帽=mAU^4;|镜=dZIN^4;|鏡=dZIN^4;|球=tShj@U^2;|网=wAN^3;|網=wAN^3;|票=phjAU^4;|送=sUN^4;|借=dZje^4;|搬=bAn^1;|抬=thaI^2;|拍=phaI^1;|抱=bAU^4;|碰=pheN^4;|摸=mo^1;|擦=tshA^1;|吹=tShweI^1;|吸=SI^1;|追=dZweI^1;|退=thweI^4;|换=hwan^4;|換=hwan^4;|课=kh@^4;|課=kh@^4;|练=ljen^4;|練=ljen^4;|习=SI^2;|習=SI^2;|试=S@^4;|試=S@^4;|考=khAU^3;|懂=dUN^3;|记=dZI^4;|記=dZI^4;|句=dZjU^4;|词=tsh@^2;|詞=tsh@^2;|笔=bI^3;|筆=bI^3;|杯=beI^1;|碗=wan^3;|盘=phAn^2;|盤=phAn^2;|筷=khwaI^4;|勺=SAU^2;|盒=h@^2;|柜=gweI^4;|櫃=gweI^4;|街=dZje^1;|阳=jAN^2;|陽=jAN^2;|湖=hU^2;|菜=tshaI^4;|糖=thAN^2;|鸭=jA^1;|鴨=jA^1;|晨=tShen^2;|午=wU^3;|西=SI^1;|南=nAn^2;|北=beI^3;|高=gAU^1;|低=dI^1;|深=Sen^1;|浅=tShjen^3;|淺=tShjen^3;|宽=khwan^1;|寬=khwan^1;|软=Zwan^3;|軟=Zwan^3;|硬=IN^4;|热=Z@^4;|熱=Z@^4;|冷=leN^3;|湿=S@^1;|濕=S@^1;|旧=dZj@U^4;|舊=dZj@U^4;|常=tShAN^2;|紫=dz@^3;|唱=tShAN^4;|叫=dZjAU^4;|讲=dZjAN^3;|講=dZjAN^3;|穿=tShwan^1;|躺=thAN^3;|洗=SI^3;|飞=feI^1;|飛=feI^1;|锁=swo^3;|鎖=swo^3;|方=fAN^1;|嘴=dzweI^3;|腿=thweI^3;|台=thaI^2;|臺=thaI^2;|条=thjAU^2;|條=thjAU^2;|张=dZAN^1;|張=dZAN^1;|滑=hwA^2;|狗=g@U^3;|犬=tShjwen^3;|猫=mAU^1;|貓=mAU^1;|鸟=njAU^3;|鳥=njAU^3;|鱼=jU^2;|魚=jU^2;|牛=nj@U^2;|羊=jAN^2;|虫=tShUN^2;|蟲=tShUN^2;|兔=thU^4;|熊=SjUN^2;|鹿=lU^4;|花=hwA^1;|草=tshAU^3;|树=SU^4;|樹=SU^4;|木=mU^4;|林=lIn^2;|森=sen^1;|山=SAn^1;|河=h@^2;|海=haI^3;|雨=jU^3;|雪=Sjwe^3;|云=jUn^2;|雲=jUn^2;|风=feN^1;|風=feN^1;|星=SIN^1;|月=jwe^4;|日=Z@^4;|土=thU^3;|石=S@^2;|竹=dZU^2;|叶=je^4;|葉=je^4;|根=gen^1;|枝=dZ@^1;|耳=er^3;|眼=jen^3;|鼻=bI^2;|牙=jA^2;|毛=mAU^2;|肉=Z@U^4;|米=mI^3;|豆=d@U^4;|茶=tShA^2;|蛋=dAn^4;|船=tShwan^2;|村=tshwen^1;|岛=dAU^3;|島=dAU^3;|岩=jen^2;|沙=SA^1;|晚=wan^3;|春=tShwen^1;|夏=SjA^4;|秋=tShj@U^1;|冬=dUN^1;|形=SIN^2;|圆=jwen^2;|圓=jwen^2;|线=Sjen^4;|線=Sjen^4;|本=ben^3;|纸=dZ@^3;|紙=dZ@^3;|字=dz@^4;|画=hwA^4;|畫=hwA^4;|歌=g@^1;|伞=sAn^3;|傘=sAn^3;|箱=SjAN^1;|袋=daI^4;|桌=dZwo^1;|椅=I^3;|窗=tShwAN^1;|鞋=Sje^2;|布=bU^4;|盐=jen^2;|鹽=jen^2;|油=j@U^2;|灰=hweI^1;|粉=fen^3;|桃=thAU^2;|梅=meI^2;|骨=gU^3;|肩=dZjen^1;|背=beI^4;|脸=ljen^3;|臉=ljen^3;|尾=weI^3;|父=fU^4;|母=mU^3;|哥=g@^1;|姐=dZje^3;|弟=dI^4;|妹=meI^4;|子=dz@^3;|客=kh@^4;|港=gAN^3;|床=tShwAN^2;|底=dI^3;|排=phaI^2;|吃=tSh@^1;|喝=h@^1;|睡=SweI^4;|写=Sje^3;|寫=Sje^3;|读=dU^2;|讀=dU^2;|猫咪=mAU^1;mI^1;|貓咪=mAU^1;mI^1;|小狗=SjAU^3;g@U^3;|小猫=SjAU^3;mAU^1;|小貓=SjAU^3;mAU^1;|动物=dUN^4;wU^4;|動物=dUN^4;wU^4;|食物=S@^2;wU^4;|饮料=In^3;ljAU^4;|飲料=In^3;ljAU^4;|水果=SweI^3;gwo^3;|苹果=phIN^2;gwo^3;|蘋果=phIN^2;gwo^3;|香蕉=SjAN^1;dZjAU^1;|面包=mjen^4;bAU^1;|麵包=mjen^4;bAU^1;|牛奶=nj@U^2;naI^3;|米饭=mI^3;fAn^4;|米飯=mI^3;fAn^4;|鸡蛋=dZI^1;dAn^4;|雞蛋=dZI^1;dAn^4;|衣服=I^1;fU^5;|鞋子=Sje^2;dz@^5;|桌子=dZwo^1;dz@^5;|椅子=I^3;dz@^5;|窗户=tShwAN^1;hU^5;|窗戶=tShwAN^1;hU^5;|钥匙=jAU^4;S@^5;|鑰匙=jAU^4;S@^5;|书=SU^1;|書=SU^1;|学校=Sjwe^2;SjAU^4;|學校=Sjwe^2;SjAU^4;|学生=Sjwe^2;SeN^1;|學生=Sjwe^2;SeN^1;|老师=lAU^3;S@^1;|老師=lAU^3;S@^1;|名字=mIN^2;dz@^5;|文字=wen^2;dz@^4;|汉字=hAn^4;dz@^4;|漢字=hAn^4;dz@^4;|语言=jU^3;jen^2;|語言=jU^3;jen^2;|问题=wen^4;thI^2;|問題=wen^4;thI^2;|回答=hweI^2;dA^2;|照片=dZAU^4;phjen^4;|电话=djen^4;hwA^4;|電話=djen^4;hwA^4;|电脑=djen^4;nAU^3;|電腦=djen^4;nAU^3;|屏幕=phIN^2;mU^4;|设置=S@^4;dZ@^4;|設置=S@^4;dZ@^4;|选择=Sjwen^3;dz@^2;|選擇=Sjwen^3;dz@^2;|保存=bAU^3;tshwen^2;|消息=SjAU^1;SI^5;|医院=I^1;jwen^4;|醫院=I^1;jwen^4;|公园=gUN^1;jwen^2;|公園=gUN^1;jwen^2;|天气=thjen^1;tShI^4;|天氣=thjen^1;tShI^4;|早上=dzAU^3;SAN^5;|晚上=wan^3;SAN^5;|昨天=dzwo^2;thjen^1;|明天=mIN^2;thjen^1;|每天=meI^3;thjen^1;|吃饭=tSh@^1;fAn^4;|吃飯=tSh@^1;fAn^4;|喝水=h@^1;SweI^3;|睡觉=SweI^4;dZjAU^4;|睡覺=SweI^4;dZjAU^4;|起床=tShI^3;tShwAN^2;|空中=khUN^1;dZUN^1;|有空=j@U^3;khUN^4;|长大=dZAN^3;dA^4;|長大=dZAN^3;dA^4;|长短=tShAN^2;dwan^3;|長短=tShAN^2;dwan^3;|长的=tShAN^2;d@^5;|長的=tShAN^2;d@^5;|大风=dA^4;feN^1;|大風=dA^4;feN^1;|耳朵=er^3;dwo^5;|眼睛=jen^3;dZIN^5;|鼻子=bI^2;dz@^5;|牙齿=jA^2;tSh@^3;|牙齒=jA^2;tSh@^3;|头发=th@U^2;fA^5;|頭髮=th@U^2;fA^5;|拜=baI^4;|啦=lA^5;|咦=I^2;|光=gwAN^1;|难=nAn^2;|難=nAn^2;|必要=bI^4;jAU^4;|自毁=dz@^4;hweI^3;|自毀=dz@^4;hweI^3;|程序=tSheN^2;SjU^4;|取消=tShjU^3;SjAU^1;|留=lj@U^2;|抛弃=phAU^1;tShI^4;|拋棄=phAU^1;tShI^4;|背叛=beI^4;phAn^4;|忘=wAN^4;|惨=thsAn^3;|慘=thsAn^3;|甩=SwaI^3;|信任=SIn^4;Zen^4;|同伴=thUN^2;bAn^4;|不知所措=bU^4;dZ@^1;swo^3;thswo^4;|做=dzwo^4;|敢=gAn^3;|相信=SjAN^1;SIn^4;|曾=tseN^2;|唯一=weI^2;I^1;|希望=SI^1;wAN^4;|早=dzAU^3;|该=gaI^1;|該=gaI^1;|公平=gUN^1;phIN^2;|独自=dU^2;dz@^4;|獨自=dU^2;dz@^4;|黑暗=heI^1;An^4;|吭=kheN^1;|毫无=hAU^2;wU^2;|毫無=hAU^2;wU^2;|预兆=jU^4;dZAU^4;|預兆=jU^4;dZAU^4;|默默=mo^4;mo^4;|悔意=hweI^3;I^4;|必须=bI^4;SjU^1;|必須=bI^4;SjU^1;|赶=gAn^3;|趕=gAn^3;|卡车=khA^3;tSh@^1;|卡車=khA^3;tSh@^1;|倒计时=dAU^4;dZI^4;S@^2;|倒計時=dAU^4;dZI^4;S@^2;|倒数=dAU^4;SU^3;|倒數=dAU^4;SU^3;|检测=dZjen^3;ths@^4;|檢測=dZjen^3;ths@^4;|侦测=dZen^1;ths@^4;|偵測=dZen^1;ths@^4;|哦=o^4;|喔=o^4;|又=j@U^4;|齐心=tShI^2;SIn^1;|齊心=tShI^2;SIn^1;|协力=Sje^2;lI^4;|協力=Sje^2;lI^4;|实现=S@^2;Sjen^4;|實現=S@^2;Sjen^4;|梦想=meN^4;SjAN^3;|夢想=meN^4;SjAN^3;|哎=aI^1;|错误=thswo^4;wU^4;|錯誤=thswo^4;wU^4;|系统=SI^4;thUN^3;|系統=SI^4;thUN^3;|致命=dZ@^4;mIN^4;|运行=jUn^4;SIN^2;|運行=jUn^4;SIN^2;|执行=dZ@^2;SIN^2;|執行=dZ@^2;SIN^2;|摔倒=SwaI^1;dAU^3;|继续=dZI^4;SjU^4;|繼續=dZI^4;SjU^4;|转=dZwan^3;|轉=dZwan^3;|圈=tShjwen^1;|逗=d@U^4;|扭=nj@U^3;|许=SjU^3;|許=SjU^3;|站=dZAn^4;|步=bU^4;|以为=I^3;weI^2;|以為=I^3;weI^2;|想=SjAN^3;|心=SIn^1;|心里=SIn^1;lI^3;|心裡=SIn^1;lI^3;|哔哔=bI^4;bI^4;|嗶嗶=bI^4;bI^4;|啵啵=bwo^1;bwo^1;|看到=khAn^4;dAU^4;|宣布=Sjwen^1;bU^4;|破产=phwo^4;tShAn^3;|破產=phwo^4;tShAn^3;|坐=dzwo^4;|超级=tShAU^1;dZI^2;|超級=tShAU^1;dZI^2;|无敌=wU^2;dI^2;|無敵=wU^2;dI^2;|机器=dZI^1;tShI^4;|機器=dZI^1;tShI^4;|可爱=kh@^3;aI^4;|可愛=kh@^3;aI^4;|喜欢=SI^3;hwan^5;|喜歡=SI^3;hwan^5;|巫师=wU^1;S@^1;|巫師=wU^1;S@^1;|下载=SjA^4;dzaI^4;|下載=SjA^4;dzaI^4;|最新=dzweI^4;SIn^1;|更新=geN^1;SIn^1;|嘎嘎=gA^1;gA^1;|叮咚=dIN^1;dUN^1;|快点=khwaI^4;djen^3;|快點=khwaI^4;djen^3;|税务员=SweI^4;wU^4;jwen^2;|稅務員=SweI^4;wU^4;jwen^2;|开心=khaI^1;SIn^1;|開心=khaI^1;SIn^1;|日本=Z@^4;ben^3;|机器人=dZI^1;tShI^4;Zen^2;|機器人=dZI^1;tShI^4;Zen^2;|感情=gAn^3;tShIN^2;|笑容=SjAU^4;ZUN^2;|财务=tsaI^2;wU^4;|財務=tsaI^2;wU^4;|稳定=wen^3;dIN^4;|穩定=wen^3;dIN^4;|就像=dZj@U^4;SjAN^4;|顶=dIN^3;|頂=dIN^3;|美梦=meI^3;meN^4;|美夢=meI^3;meN^4;|舞=wU^3;|傻鹅=SA^3;@^2;|傻鵝=SA^3;@^2;|挠挠=nAU^2;nAU^5;|搔搔=sAU^1;sAU^1;|痒=jAN^3;|癢=jAN^3;|点亮=djen^3;ljAN^4;|點亮=djen^3;ljAN^4;|一天=I^4;thjen^1;|呜呜=wU^1;wU^1;|嗚嗚=wU^1;wU^1;|欢呼=hwan^1;hU^1;|歡呼=hwan^1;hU^1;|分享=fen^1;SjAN^3;|秘密=mI^4;mI^4;|因为=In^1;weI^4;|因為=In^1;weI^4;|不停=bU^4;thIN^2;|瓶=phIN^2;|药水=jAU^4;SweI^3;|藥水=jAU^4;SweI^3;|爱=aI^4;|愛=aI^4;|宝贝=bAU^3;beI^4;|寶貝=bAU^3;beI^4;|表白=bjAU^3;baI^2;|今天=dZIn^1;thjen^1;|特别=th@^4;pje^2;|特別=th@^4;pje^2;|偏爱=phjen^1;aI^4;|偏愛=phjen^1;aI^4;|生活=SeN^1;hwo^2;|美好=meI^3;hAU^3;|启动=tShI^3;dUN^4;|啟動=tShI^3;dUN^4;|只要=dZ@^3;jAU^4;|想到=SjAN^3;dAU^4;|准备=dZwen^3;beI^4;|準備=dZwen^3;beI^4;|开始=khaI^1;S@^3;|開始=khaI^1;S@^3;|结束=dZje^2;SU^4;|結束=dZje^2;SU^4;|复活=fU^4;hwo^2;|復活=fU^4;hwo^2;|撤离=tSh@^4;lI^2;|撤離=tSh@^4;lI^2;|提取=thI^2;tShjU^3;|出来=tShU^1;laI^5;|出來=tShU^1;laI^5;|回来=hweI^2;laI^5;|回來=hweI^2;laI^5;|起来=tShI^3;laI^5;|起來=tShI^3;laI^5;|起来了=tShI^3;laI^5;l@^5;|起來了=tShI^3;laI^5;l@^5;|不会=bU^2;hweI^4;|不會=bU^2;hweI^4;|不用=bU^2;jUN^4;|不对=bU^2;dweI^4;|不對=bU^2;dweI^4;|不见=bU^2;dZjen^4;|不見=bU^2;dZjen^4;|不怕=bU^2;phA^4;|一下=I^2;SjA^4;|一点=I^4;djen^3;|一點=I^4;djen^3;|等等=deN^3;deN^5;|好的=hAU^3;d@^5;|没问题=meI^2;wen^4;thI^2;|沒問題=meI^2;wen^4;thI^2;|没关系=meI^2;gwan^1;SI^5;|沒關係=meI^2;gwan^1;SI^5;|看见=khAn^4;dZjen^4;|看見=khAn^4;dZjen^4;|听见=thIN^1;dZjen^4;|聽見=thIN^1;dZjen^4;|听到=thIN^1;dAU^4;|聽到=thIN^1;dAU^4;|便宜=pjen^2;I^5;|小声=SjAU^3;SeN^1;|小聲=SjAU^3;SeN^1;|大声=dA^4;SeN^1;|大聲=dA^4;SeN^1;|声音=SeN^1;In^1;|聲音=SeN^1;In^1;|重生=tShUN^2;SeN^1;|还有=haI^2;j@U^3;|還有=haI^2;j@U^3;|还给=hwan^2;geI^3;|還給=hwan^2;geI^3;|还钱=hwan^2;tShjen^2;|還錢=hwan^2;tShjen^2;|长按=tShAN^2;An^4;|長按=tShAN^2;An^4;|谁=SeI^2;|誰=SeI^2;|请=tShIN^3;|請=tShIN^3;|问=wen^4;|問=wen^4;|题=thI^2;|題=thI^2;|为=weI^4;|為=weI^4;|因=In^1;|所=swo^3;|但=dAn^4;|和=h@^2;|或=hwo^4;|如=ZU^2;|果=gwo^3;|就=dZj@U^4;|才=tsaI^2;|已=I^3;|经=dZIN^1;|經=dZIN^1;|正=dZeN^4;|最=dzweI^4;|更=geN^4;|得=d@^5;|地=dI^4;|好像=hAU^3;SjAN^4;|到=dAU^4;|从=thsUN^2;|從=thsUN^2;|被=beI^4;|让=ZAN^4;|讓=ZAN^4;|起=tShI^3;|跳=thjAU^4;|蹲=dwen^1;|爬=phA^2;|躲=dwo^3;|藏=tsAN^2;|冲=tShUN^1;|衝=tShUN^1;|打=dA^3;|扔=ZeN^1;|丢=dZj@U^1;|丟=dZj@U^1;|抓=dZwA^1;|拉=lA^1;|按=An^4;|住=dZU^4;|接=dZje^1;|收=S@U^1;|集=dZI^2;|放下=fAN^4;SjA^4;|够=g@U^4;|夠=g@U^4;|空=khUN^1;|满=mAn^3;|滿=mAn^3;|剩=SeN^4;|失=S@^1;|败=baI^4;|敗=baI^4;|赢=IN^2;|贏=IN^2;|输=SU^1;|輸=SU^1;|声=SeN^1;|聲=SeN^1;|音=In^1;|静=dZIN^4;|靜=dZIN^4;|关掉=gwan^1;djAU^4;|關掉=gwan^1;djAU^4;|等下=deN^3;SjA^4;|等我=deN^3;wo^3;|等一下=deN^3;I^2;SjA^4;|路=lU^4;|口=kh@U^3;|通=thUN^1;|道=dAU^4;|墙=tShjAN^2;|牆=tShjAN^2;|桥=tShjAU^2;|橋=tShjAU^2;|洞=dUN^4;|水=SweI^3;|火=hwo^3;|冰=bIN^1;|头=th@U^2;|頭=th@U^2;|脚=dZjAU^3;|腳=dZjAU^3;|身=Sen^1;|体=thI^3;|體=thI^3;|伤=SAN^1;|傷=SAN^1;|害=haI^4;|摔=SwaI^1;|碎=sweI^4;|掉=djAU^4;|商=SAN^1;|店=djen^4;|价=dZjA^4;|價=dZjA^4;|格=g@^2;|升=SeN^1;|级=dZI^2;|級=dZI^2;|装=dZwAN^1;|裝=dZwAN^1;|备=beI^4;|備=beI^4;|黄=hwAN^2;|黃=hwAN^2;|红=hUN^2;|紅=hUN^2;|蓝=lAn^2;|藍=lAn^2;|绿=ljU^4;|綠=ljU^4;|白=baI^2;|黑=heI^1;|金=dZIn^1;|色=s@^4;|两=ljAN^3;|兩=ljAN^3;|每=meI^3;|次=ths@^4;|第=dI^4;|秒=mjAU^3;|分=fen^1;|钟=dZUN^1;|鐘=dZUN^1;|时=S@^2;|時=S@^2;|候=h@U^4;|钱够了=tShjen^2;g@U^4;l@^5;|錢夠了=tShjen^2;g@U^4;l@^5;|没电=meI^2;djen^4;|沒電=meI^2;djen^4;|没血=meI^2;Sjwe^4;|沒血=meI^2;Sjwe^4;|救我=dZj@U^4;wo^3;|救他=dZj@U^4;thA^1;|你好=nI^2;hAU^3;|您好=nIn^2;hAU^3;|谢谢=Sje^4;Sje^5;|謝謝=Sje^4;Sje^5;|什么=Sen^2;m@^5;|什麼=Sen^2;m@^5;|怎么=dzen^3;m@^5;|怎麼=dzen^3;m@^5;|没事=meI^2;S@^4;|沒事=meI^2;S@^4;|小心=SjAU^3;SIn^1;|再见=dzaI^4;dZjen^4;|再見=dzaI^4;dZjen^4;|对不起=dweI^4;bU^5;tShI^3;|對不起=dweI^4;bU^5;tShI^3;|东西=dUN^1;SI^5;|東西=dUN^1;SI^5;|朋友=pheN^2;j@U^5;|我们=wo^3;men^5;|我們=wo^3;men^5;|你们=nI^3;men^5;|你們=nI^3;men^5;|他们=thA^1;men^5;|他們=thA^1;men^5;|这里=dZ@^4;lI^3;|這裡=dZ@^4;lI^3;|那里=nA^4;lI^3;|那裡=nA^4;lI^3;|哪里=nA^3;lI^3;|哪裡=nA^3;lI^3;|知道=dZ@^1;dAU^5;|重来=tShUN^2;laI^2;|重來=tShUN^2;laI^2;|重新=tShUN^2;SIn^1;|重量=dZUN^4;ljAN^4;|银行=In^2;hAN^2;|銀行=In^2;hAN^2;|行走=SIN^2;dz@U^3;|音乐=In^1;jwe^4;|音樂=In^1;jwe^4;|快乐=khwaI^4;l@^4;|快樂=khwaI^4;l@^4;|第一=dI^4;I^1;|一样=I^2;jAN^4;|一樣=I^2;jAN^4;|一个=I^2;g@^4;|一個=I^2;g@^4;|一起=I^4;tShI^3;|不要=bU^2;jAU^4;|不是=bU^2;S@^4;|不动=bU^2;dUN^4;|不動=bU^2;dUN^4;|零=lIN^2;|一=I^1;|二=Ar^4;|三=sAn^1;|四=s@^4;|五=wU^3;|六=lj@U^4;|七=tShI^1;|八=bA^1;|九=dZj@U^3;|十=S@^2;|百=baI^3;|千=tShjen^1;|万=wAn^4;|萬=wAn^4;|亿=I^4;|億=I^4;|我=wo^3;|你=nI^3;|您=nIn^2;|他=thA^1;|她=thA^1;|它=thA^1;|们=men^5;|們=men^5;|的=d@^5;|了=l@^5;|吗=mA^5;|嗎=mA^5;|呢=n@^5;|啊=A^5;|吧=bA^5;|是=S@^4;|不=bU^4;|没=meI^2;|沒=meI^2;|有=j@U^3;|要=jAU^4;|能=neN^2;|可=kh@^3;|以=I^3;|会=hweI^4;|會=hweI^4;|在=dzaI^4;|这=dZ@^4;|這=dZ@^4;|那=nA^4;|哪=nA^3;|里=lI^3;|裡=lI^3;|来=laI^2;|來=laI^2;|去=tShjU^4;|救=dZj@U^4;|命=mIN^4;|帮=bAN^1;|幫=bAN^1;|忙=mAN^2;|助=dZU^4;|快=khwaI^4;|慢=mAn^4;|跑=phAU^3;|走=dz@U^3;|停=thIN^2;|等=deN^3;|动=dUN^4;|動=dUN^4;|别=bje^2;|別=bje^2;|看=khAn^4;|听=thIN^1;|聽=thIN^1;|说=Swo^1;|說=Swo^1;|找=dzAU^3;|拿=nA^2;|放=fAN^4;|下=SjA^4;|上=SAN^4;|前=tShjen^2;|后=h@U^4;|後=h@U^4;|面=mjen^4;|左=dzwo^3;|右=j@U^4;|边=bjen^1;|邊=bjen^1;|外=waI^4;|中=dZUN^1;|间=dZjen^1;|間=dZjen^1;|旁=phAN^2;|近=dZIn^4;|远=jwen^3;|遠=jwen^3;|怪=gwaI^4;|物=wU^4;|敌=dI^2;|敵=dI^2;|人=Zen^2;|鬼=gweI^3;|危=weI^1;|险=Sjen^3;|險=Sjen^3;|安=An^1;|全=tShjwen^2;|死=s@^3;|活=hwo^2;|血=Sjwe^4;|药=jAU^4;|藥=jAU^4;|痛=thUN^4;|好=hAU^3;|坏=hwaI^4;|壞=hwaI^4;|大=dA^4;|小=SjAU^3;|推=thweI^1;|车=tSh@^1;|車=tSh@^1;|把=bA^3;|带=daI^4;|帶=daI^4;|过=gwo^4;|過=gwo^4;|门=men^2;|門=men^2;|开=khaI^1;|開=khaI^1;|关=gwan^1;|關=gwan^1;|房=fAN^2;|楼=l@U^2;|樓=l@U^2;|梯=thI^1;|电=djen^4;|電=djen^4;|池=tSh@^2;|灯=deN^1;|燈=deN^1;|手=S@U^3;|枪=tShjAN^1;|槍=tShjAN^1;|钱=tShjen^2;|錢=tShjen^2;|买=maI^3;|買=maI^3;|卖=maI^4;|賣=maI^4;|值=dZ@^2;|贵=gweI^4;|貴=gweI^4;|便=bjen^4;|宜=I^2;|重=dZUN^4;|轻=tShIN^1;|輕=tShIN^1;|多=dwo^1;|少=SAU^3;|点=djen^3;|點=djen^3;|个=g@^4;|個=g@^4;|只=dZ@^1;|隻=dZ@^1;|对=dweI^4;|對=dweI^4;|错=thswo^4;|錯=thswo^4;|也=je^3;|都=d@U^1;|很=hen^3;|太=thaI^4;|真=dZen^1;|还=haI^2;|還=haI^2;|再=dzaI^4;|见=dZjen^4;|見=dZjen^4;|谢=Sje^4;|謝=Sje^4;|现=Sjen^4;|現=Sjen^4;|回=hweI^2;|出=tShU^1;|进=dZIn^4;|進=dZIn^4;|入=ZU^4;|跟=gen^1;|着=dZ@^5;|著=dZ@^5;|给=geI^3;|給=geI^3;|用=jUN^4;|完=wAn^2;|成=tSheN^2;|妈=mA^1;|媽=mA^1;|麻=mA^2;|马=mA^3;|馬=mA^3;|骂=mA^4;|罵=mA^4;|哈=hA^1;|笑=SjAU^4;|游=j@U^2;|遊=j@U^2;|戏=SI^4;|戲=SI^4;|玩=wAn^2;|家=dZjA^1;|队=dweI^4;|隊=dweI^4;|友=j@U^3;", _addCharacterReadings: true);

	private static readonly Dictionary<string, string> japaneseCharacterReadings = ReadingTable("犬=いぬ|猫=ねこ|鳥=とり|魚=さかな|牛=うし|馬=うま|羊=ひつじ|虫=むし|花=はな|草=くさ|木=き|林=はやし|森=もり|山=やま|川=かわ|海=うみ|空=そら|雨=あめ|雪=ゆき|雲=くも|風=かぜ|星=ほし|月=つき|日=ひ|土=つち|石=いし|竹=たけ|糸=いと|玉=たま|貝=かい|耳=みみ|目=め|口=くち|鼻=はな|歯=は|毛=け|肉=にく|米=こめ|麦=むぎ|豆=まめ|茶=ちゃ|卵=たまご|船=ふね|村=むら|町=まち|橋=はし|島=しま|坂=さか|畑=はたけ|池=いけ|谷=たに|岩=いわ|砂=すな|羽=はね|朝=あさ|昼=ひる|夜=よる|春=はる|夏=なつ|秋=あき|冬=ふゆ|年=とし|時=とき|週=しゅう|色=いろ|形=かたち|丸=まる|線=せん|点=てん|角=かど|数=かず|本=ほん|紙=かみ|字=じ|絵=え|歌=うた|笛=ふえ|鈴=すず|鐘=かね|笠=かさ|傘=かさ|箱=はこ|袋=ふくろ|瓶=びん|皿=さら|机=つくえ|棚=たな|窓=まど|鍵=かぎ|靴=くつ|服=ふく|布=ぬの|糊=のり|塩=しお|油=あぶら|湯=ゆ|氷=こおり|煙=けむり|灰=はい|粉=こな|桃=もも|桜=さくら|梅=うめ|葉=は|根=ね|枝=えだ|種=たね|実=み|皮=かわ|骨=ほね|胸=むね|肩=かた|腕=うで|指=ゆび|首=くび|腹=はら|背=せ|爪=つめ|髪=かみ|顔=かお|鼻=はな|尾=お|翼=つばさ|父=ちち|母=はは|兄=あに|姉=あね|弟=おとうと|妹=いもうと|子=こ|親=おや|友=とも|客=きゃく|国=くに|里=さと|道=みち|駅=えき|港=みなと|庭=にわ|畳=たたみ|宿=やど|家=いえ|底=そこ|端=はし|横=よこ|縦=たて|列=れつ|順=じゅん|次=つぎ|他=ほか|皆=みんな|学=がく|気=き|休=きゅう|金=かね|見=けん|校=こう|出=しゅつ|女=おんな|小=しょう|正=せい|生=せい|夕=ゆう|先=さき|早=そう|大=だい|男=おとこ|天=てん|田=た|入=にゅう|文=ぶん|名=な|立=りつ|引=いん|園=えん|遠=えん|科=か|画=が|回=かい|会=かい|楽=らく|活=かつ|間=あいだ|汽=き|記=き|帰=き|弓=ゆみ|京=きょう|強=きょう|教=きょう|近=きん|計=けい|元=げん|言=げん|原=はら|戸=と|古=こ|午=ご|語=ご|工=こう|公=こう|広=こう|交=こう|考=こう|行=こう|高=こう|黄=き|合=ごう|才=さい|細=さい|作=さく|算=さん|止=し|市=し|矢=や|思=し|自=じ|室=しつ|社=しゃ|弱=じゃく|書=しょ|少=しょう|場=ば|食=しょく|新=しん|図=ず|西=にし|晴=せい|切=せつ|組=くみ|走=そう|多=た|太=たい|台=だい|地=ち|知=ち|長=ちょう|直=ちょく|通=つう|電=でん|当=とう|東=ひがし|答=とう|同=どう|読=どく|内=うち|南=みなみ|売=ばい|買=ばい|半=はん|番=ばん|分=ぶん|聞=ぶん|方=ほう|北=きた|毎=まい|明=めい|鳴=めい|門=もん|野=の|用=よう|曜=よう|来=らい|理=り|話=はなし");

	private static readonly HashSet<string> japaneseVerbContinuativeStems = new HashSet<string>(StringComparer.Ordinal);

	private static readonly Dictionary<string, string> japaneseReadings = JapaneseReadingTable("大きな=おおきな|小さな=ちいさな|手紙=てがみ|椅子=いす|子犬=こいぬ|子猫=こねこ|動物=どうぶつ|花火=はなび|学校=がっこう|先生=せんせい|学生=がくせい|電話=でんわ|電車=でんしゃ|天気=てんき|公園=こうえん|病院=びょういん|食べ物=たべもの|飲み物=のみもの|昨日=きのう|明日=あした|毎日=まいにち|今年=ことし|去年=きょねん|来年=らいねん|名前=なまえ|言葉=ことば|文字=もじ|漢字=かんじ|会話=かいわ|質問=しつもん|返事=へんじ|番号=ばんごう|写真=しゃしん|画面=がめん|音声=おんせい|操作=そうさ|設定=せってい|選択=せんたく|変更=へんこう|保存=ほぞん|人々=ひとびと|時々=ときどき|日々=ひび|山々=やまやま|木々=きぎ|色々=いろいろ|次々=つぎつぎ|少々=しょうしょう|段々=だんだん|別々=べつべつ|様々=さまざま|元々=もともと|久々=ひさびさ|近々=ちかぢか|戻ら=もどら|残り=のこり|時間=じかん|痛=いた|終わ=おわ|終わり=おわり|光=ひかり|悲し=かなし|自爆=じばく|見捨て=みすて|裏切=うらぎ|忘れ=わすれ|忘=わす|友達=ともだち|置き去り=おきざり|全員=ぜんいん|信じ=しんじ|人=ひと|人たち=ひとたち|途方=とほう|暮れ=くれ|頼り=たより|暗闇=くらやみ|言わ=いわ|前触れ=まえぶれ|黙って=だまって|振り返=ふりかえ|秒=びょう|検知=けんち|力=ちから|合わせ=あわせ|思って=おもって|頑張=がんば|家族=かぞく|致命的=ちめいてき|実行時=じっこうじ|転ん=ころん|踊=おど|体=からだ|動き=うごき|続け=つづけ|回って=まわって|楽しま=たのしま|固ま=かたま|一歩=いっぽ|歩=ほ|税務官=ぜいむかん|心=こころ|破産=はさん|宣言=せんげん|乗り=のり|一番=いちばん|好き=すき|魔法使い=まほうつかい|考える=かんがえる|最新=さいしん|更新=こうしん|税金=ぜいきん|喜ばせ=よろこばせ|日本=にほん|行き=いき|恋心=こいごころ|笑顔=えがお|財政=ざいせい|安定=あんてい|最高=さいこう|夢=ゆめ|今日=きょう|明るく=あかるく|秘密=ひみつ|分け合い=わけあい|止まら=とまら|大好き=だいすき|大切=たいせつ|恋人=こいびと|愛=あい|告白=こくはく|超=ちょう|人生=じんせい|起動=きどう|幸せ=しあわせ|気をつけ=きをつけ|気づい=きづい|気付い=きづい|気づく=きづく|気付く=きづく|気にし=きにし|急い=いそい|急ぐ=いそぐ|急げ=いそげ|危な=あぶな|敵が来た=てきがきた|来た=きた|来ない=こない|来なさい=きなさい|来な=こな|来ます=きます|来まし=きまし|来られ=こられ|来れ=これ|見つけ=みつけ|見つか=みつか|誰か=だれか|何か=なにか|何も=なにも|何人=なんにん|何時=なんじ|何で=なんで|何を=なにを|何が=なにが|一回=いっかい|二回=にかい|三回=さんかい|一階=いっかい|二階=にかい|三階=さんがい|一個=いっこ|二個=にこ|三個=さんこ|一つ=ひとつ|二つ=ふたつ|三つ=みっつ|四つ=よっつ|無理=むり|無事=ぶじ|無駄=むだ|平気=へいき|大事=だいじ|必要=ひつよう|重い=おもい|軽い=かるい|強い=つよい|弱い=よわい|怖い=こわい|音=おと|声=こえ|静か=しずか|足音=あしおと|物音=ものおと|聞け=きけ|音量=おんりょう|近い=ちかい|遠く=とおく|遠すぎ=とおすぎ|敵は=てきわ|今は=いまわ|これは=これわ|それは=それわ|あれは=あれわ|ここは=ここわ|そこは=そこわ|物=もの|宝=たから|荷物=にもつ|押し=おし|押す=おす|押せ=おせ|引い=ひい|引く=ひく|投げ=なげ|投げる=なげる|捨て=すて|拾え=ひろえ|拾わ=ひろわ|止めて=とめて|触ら=さわら|壊さ=こわさ|落とさ=おとさ|取ら=とら|開けな=あけな|開く=ひらく|隠れ=かくれ|隠し=かくし|使っ=つかっ|使う=つかう|使え=つかえ|充電=じゅうでん|電源=でんげん|電池切れ=でんちぎれ|充電器=じゅうでんき|懐中電灯=かいちゅうでんとう|地図=ちず|店=みせ|買っ=かっ|買い=かい|売っ=うっ|赤=あか|青=あお|緑=みどり|黄色=きいろ|白=しろ|黒=くろ|壁=かべ|床=ゆか|天井=てんじょう|穴=あな|水=みず|火=ひ|足りない=たりない|足り=たり|十分=じゅうぶん|半分=はんぶん|残り=のこり|残っ=のこっ|成功=せいこう|失敗=しっぱい|復活=ふっかつ|脱出=だっしゅつ|回収=かいしゅう|集合=しゅうごう|目標=もくひょう|味方=みかた|死体=したい|頭=あたま|手=て|足=あし|落下=らっか|罠=わな|戻れ=もどれ|帰っ=かえっ|出ろ=でろ|出ない=でない|入れて=いれて|入れる=いれる|入れ=はいれ|来てください=きてください|待ってください=まってください|分かる=わかる|分かり=わかり|分かっ=わかっ|私は=わたしわ|僕は=ぼくわ|俺は=おれわ|助け=たすけ|動か=うごか|動い=うごい|動く=うごく|後ろ=うしろ|敵=てき|持って=もって|持つ=もつ|持ち=もち|大丈夫=だいじょうぶ|危ない=あぶない|危険=きけん|安全=あんぜん|逃げ=にげ|逃走=とうそう|走っ=はしっ|走る=はしる|走れ=はしれ|止ま=とま|止め=とめ|待っ=まっ|待て=まて|行く=いく|行こ=いこ|行っ=いっ|行け=いけ|来て=きて|来る=くる|来い=こい|見て=みて|見る=みる|見え=みえ|聞こ=きこ|聞い=きい|聞く=きく|話し=はなし|話す=はなす|開け=あけ|開い=あい|閉め=しめ|閉じ=とじ|拾っ=ひろっ|拾う=ひろう|落と=おと|落ち=おち|置い=おい|置く=おく|運ん=はこん|運ぶ=はこぶ|壊れ=こわれ|壊す=こわす|戻っ=もどっ|戻る=もどる|帰ろ=かえろ|帰る=かえる|入っ=はいっ|入る=はいる|出て=でて|出る=でる|取っ=とっ|取る=とる|死ん=しん|死ぬ=しぬ|生き=いき|分かった=わかった|分から=わから|了解=りょうかい|お願い=おねがい|一緒=いっしょ|本当=ほんとう|大きい=おおきい|小さい=ちいさい|早く=はやく|速く=はやく|右=みぎ|左=ひだり|前=まえ|後=あと|上=うえ|下=した|中=なか|外=そと|奥=おく|近く=ちかく|遠い=とおい|隣=となり|部屋=へや|階段=かいだん|扉=とびら|出口=でぐち|入口=いりぐち|回復=かいふく|体力=たいりょく|薬=くすり|電池=でんち|電気=でんき|武器=ぶき|銃=じゅう|台車=だいしゃ|車=くるま|お金=おかね|価値=かち|高い=たかい|安い=やすい|買う=かう|売る=うる|私=わたし|僕=ぼく|俺=おれ|君=きみ|誰=だれ|何=なに|今=いま|時間=じかん|全部=ぜんぶ|準備=じゅんび|完了=かんりょう|開始=かいし|終了=しゅうりょう|仲間=なかま|一人=ひとり|二人=ふたり|三人=さんにん|一=いち|二=に|三=さん|四=よん|五=ご|六=ろく|七=なな|八=はち|九=きゅう|十=じゅう|百=ひゃく|千=せん|万=まん|円=えん");

	private static readonly Dictionary<string, string> arabicReadings = ReadingTable("راحل=ر\u064eاح\u0650ل|وداعا=و\u064eد\u064eاع\u064bا|أراك=أ\u064eر\u064eاك\u064e|لاحقا=ل\u064eاح\u0650ق\u064bا|سلام=س\u064eل\u064eام|اللقاء=الل\u0651\u0650ق\u064eاء|سيؤلم=س\u064eي\u064fؤ\u0652ل\u0650م|أمري=أ\u064eم\u0652ر\u0650ي|النور=الن\u0651\u064fور|محزن=م\u064fح\u0652ز\u0650ن|لكنه=ل\u064eك\u0650ن\u0651\u064eه\u064f|ضروري=ض\u064eر\u064fور\u0650ي\u0651|تم=ت\u064eم\u0651\u064e|إلغاء=إ\u0650ل\u0652غ\u064eاء|تسلسل=ت\u064eس\u064eل\u0652س\u064fل|التدمير=الت\u0651\u064eد\u0652م\u0650ير|الذاتي=الذ\u0651\u064eات\u0650ي\u0651|لقد=ل\u064eق\u064eد\u0652|تركتني=ت\u064eر\u064eك\u0652ت\u064eن\u0650ي|تخلوا=ت\u064eخ\u064eل\u0651\u064eو\u0652ا|عني=ع\u064eن\u0651\u0650ي|فريقي=ف\u064eر\u0650يق\u0650ي|خانني=خ\u064eان\u064eن\u0650ي|الجميع=ال\u0652ج\u064eم\u0650يع|نسيني=ن\u064eس\u0650ي\u064eن\u0650ي|أصدقائي=أ\u064eص\u0652د\u0650ق\u064eائ\u0650ي|تسببوا=ت\u064eس\u064eب\u0651\u064eب\u064fوا|بهلاكي=ب\u0650ه\u064eل\u064eاك\u0650ي|الفريق=ال\u0652ف\u064eر\u0650يق|هجرني=ه\u064eج\u064eر\u064eن\u0650ي|المجموعة=ال\u0652م\u064eج\u0652م\u064fوع\u064eة|تخلت=ت\u064eخ\u064eل\u0651\u064eت\u0652|كلهم=ك\u064fل\u0651\u064fه\u064fم\u0652|وثقت=و\u064eث\u0650ق\u0652ت\u064f|بهم=ب\u0650ه\u0650م\u0652|تركوني=ت\u064eر\u064eك\u064fون\u0650ي|رفاقي=ر\u0650ف\u064eاق\u0650ي|بالضياع=ب\u0650الض\u0651\u064eي\u064eاع|لم=ل\u064eم\u0652|ينتظروا=ي\u064eن\u0652ت\u064eظ\u0650ر\u064fوا|فعلت=ف\u064eع\u064eل\u0652ت\u064f|خطأ=خ\u064eط\u064eأ|أصدق=أ\u064fص\u064eد\u0651\u0650ق|كيف=ك\u064eي\u0652ف\u064e|استطاعوا=ا\u0650س\u0652ت\u064eط\u064eاع\u064fوا|يمكن=ي\u064fم\u0652ك\u0650ن|يحدث=ي\u064eح\u0652د\u064fث|وحدي=و\u064eح\u0652د\u0650ي|كانوا=ك\u064eان\u064fوا|أملي=أ\u064eم\u064eل\u0650ي|الوحيد=ال\u0652و\u064eح\u0650يد|كان=ك\u064eان\u064e|علي=ع\u064eل\u064eي\u0651\u064e|أعرف=أ\u064eع\u0652ر\u0650ف|ظلم=ظ\u064fل\u0652م|كبير=ك\u064eب\u0650ير|خلفهم=خ\u064eل\u0652ف\u064eه\u064fم\u0652|لأهلك=ل\u0650أ\u064eه\u0652ل\u064eك\u064e|هجروني=ه\u064eج\u064eر\u064fون\u0650ي|وحيدا=و\u064eح\u0650يد\u064bا|الظلام=الظ\u0651\u064eل\u064eام|دون=د\u064fون\u064e|كلمة=ك\u064eل\u0650م\u064eة|تحذير=ت\u064eح\u0652ذ\u0650ير|بصمت=ب\u0650ص\u064eم\u0652ت|خانوني=خ\u064eان\u064fون\u0650ي|يلتفتوا=ي\u064eل\u0652ت\u064eف\u0650ت\u064fوا|نسوني=ن\u064eس\u064fون\u0650ي|ندم=ن\u064eد\u064eم|والآن=و\u064eال\u0652آن|يجب=ي\u064eج\u0650ب|أصل=أ\u064eص\u0650ل|الشاحنة=الش\u0651\u064eاح\u0650ن\u064eة|خلال=خ\u0650ل\u064eال|خيانة=خ\u0650ي\u064eان\u064eة|رصد=ر\u064eص\u0652د|فشلت=ف\u064eش\u0650ل\u0652ت\u064f|ليس=ل\u064eي\u0652س\u064e|بالتعاون=ب\u0650الت\u0651\u064eع\u064eاو\u064fن|نحقق=ن\u064fح\u064eق\u0651\u0650ق|الأحلام=ال\u0652أ\u064eح\u0652ل\u064eام|ظننت=ظ\u064eن\u064eن\u0652ت\u064f|أننا=أ\u064eن\u0651\u064eن\u064eا|أصدقاء=أ\u064eص\u0652د\u0650ق\u064eاء|معا=م\u064eع\u064bا|عائلة=ع\u064eائ\u0650ل\u064eة|النظام=الن\u0651\u0650ظ\u064eام|فادح=ف\u064eاد\u0650ح|أثناء=أ\u064eث\u0652ن\u064eاء|أسقط=أ\u064eس\u0652ق\u064fط|أتساقط=أ\u064eت\u064eس\u064eاق\u064eط|الحركة=ال\u0652ح\u064eر\u064eك\u064eة|مسموحة=م\u064eس\u0652م\u064fوح\u064eة|ارقص=ا\u064fر\u0652ق\u064fص|اركض=ا\u064fر\u0652ك\u064fض|حرك=ح\u064eر\u0651\u0650ك|جسمك=ج\u0650س\u0652م\u064eك\u064e|استمر=ا\u0650س\u0652ت\u064eم\u0650ر\u0651|أسرع=أ\u064eس\u0652ر\u0650ع|در=د\u064fر\u0652|حول=ح\u064eو\u0652ل\u064e|نفسك=ن\u064eف\u0652س\u064eك\u064e|أمتعني=أ\u064eم\u0652ت\u0650ع\u0652ن\u0650ي|تمايل=ت\u064eم\u064eاي\u064eل|ممنوع=م\u064eم\u0652ن\u064fوع|تجمد=ت\u064eج\u064eم\u0651\u064eد|قف=ق\u0650ف\u0652|ساكنا=س\u064eاك\u0650ن\u064bا|ولا=و\u064eل\u064eا|خطوة=خ\u064fط\u0652و\u064eة|ابق=ا\u0650ب\u0652ق\u064e|مكانك=م\u064eك\u064eان\u064eك\u064e|واحد=و\u064eاح\u0650د|اثنان=ا\u0650ث\u0652ن\u064eان|ثلاثة=ث\u064eل\u064eاث\u064eة|أنني=أ\u064eن\u0651\u064eن\u0650ي|أشعر=أ\u064eش\u0652ع\u064fر|بمشاعر=ب\u0650م\u064eش\u064eاع\u0650ر|تجاهك=ت\u0650ج\u064eاه\u064eك\u064e|أميل=أ\u064eم\u0650يل|بشكل=ب\u0650ش\u064eك\u0652ل|خاص=خ\u064eاص\u0651|يجعل=ي\u064eج\u0652ع\u064eل\u064f|قلبي=ق\u064eل\u0652ب\u0650ي|يقول=ي\u064eق\u064fول\u064f|بيب=ب\u0650يب|بوب=ب\u064fوب|كلما=ك\u064fل\u0651\u064eم\u064eا|أعلن=أ\u064fع\u0652ل\u0650ن\u064f|إفلاسي=إ\u0650ف\u0652ل\u064eاس\u0650ي|فقط=ف\u064eق\u064eط\u0652|ركوب=ر\u064fك\u064fوب\u064e|مع=م\u064eع\u064e|لطيف=ل\u064eط\u0650يف\u064c|جدا=ج\u0650د\u0651\u064bا|بطريقة=ب\u0650ط\u064eر\u0650يق\u064eة\u064d|آلية=آل\u0650ي\u0651\u064eة|أليس=أ\u064eل\u064eي\u0652س\u064e|كذلك=ك\u064eذ\u064eل\u0650ك\u064e|هو=ه\u064fو\u064e|ساحري=س\u064eاح\u0650ر\u0650ي|المفضل=ال\u0652م\u064fف\u064eض\u0651\u064eل|أن=أ\u064eن\u0652|أكون=أ\u064eك\u064fون\u064e|بشدة=ب\u0650ش\u0650د\u0651\u064eة|التفكير=الت\u0651\u064eف\u0652ك\u0650ير\u064f|في=ف\u0650ي|يجعلني=ي\u064eج\u0652ع\u064eل\u064fن\u0650ي|أنزل=أ\u064fن\u064eز\u0651\u0650ل\u064f|أحدث=أ\u064eح\u0652د\u064eث\u064e|تحديث=ت\u064eح\u0652د\u0650يث|يا=ي\u064eا|تجعلني=ت\u064eج\u0652ع\u064eل\u064fن\u0650ي|أقول=أ\u064eق\u064fول\u064f|غاغا=غ\u064eاغ\u064eا|دينغ=د\u0650ين\u0652غ|دونغ=د\u064fون\u0652غ|أتطلع=أ\u064eت\u064eط\u064eل\u0651\u064eع\u064f|لإسعاد=ل\u0650إ\u0650س\u0652ع\u064eاد\u0650|جابي=ج\u064eاب\u0650ي|الضرائب=الض\u0651\u064eر\u064eائ\u0650ب|مجددا=م\u064fج\u064eد\u0651\u064eد\u064bا|الذهاب=الذ\u0651\u064eه\u064eاب\u064e|اليابان=ال\u0652ي\u064eاب\u064eان|أظن=أ\u064eظ\u064fن\u0651\u064f|لدي=ل\u064eد\u064eي\u0651\u064e|مشاعر=م\u064eش\u064eاع\u0650ر\u064e|تجاه=ت\u0650ج\u064eاه\u064e|لديه=ل\u064eد\u064eي\u0652ه\u0650|الابتسامة=ال\u0652ا\u0650ب\u0652ت\u0650س\u064eام\u064eة\u064f|الأكثر=ال\u0652أ\u064eك\u0652ث\u064eر\u064f|استقرارا=ا\u0650س\u0652ت\u0650ق\u0652ر\u064eار\u064bا|ماليا=م\u064eال\u0650ي\u0651\u064bا|يشبه=ي\u064fش\u0652ب\u0650ه\u064f|حلما=ح\u064fل\u0652م\u064bا|بأفضل=ب\u0650أ\u064eف\u0652ض\u064eل\u0650|ترقية=ت\u064eر\u0652ق\u0650ي\u064eة|أرقص=أ\u064eر\u0652ق\u064fص\u064f|كروبوت=ك\u064eر\u064fوب\u064fوت\u064d|داخلي=د\u064eاخ\u0650ل\u0650ي|إوزتي=إ\u0650و\u064eز\u0651\u064eت\u0650ي|المفضلة=ال\u0652م\u064fف\u064eض\u0651\u064eل\u064eة\u064f|المضحكة=ال\u0652م\u064fض\u0652ح\u0650ك\u064eة|لدغدغة=ل\u0650د\u064eغ\u0652د\u064eغ\u064eة\u0650|تنير=ت\u064fن\u0650ير\u064f|يومي=ي\u064eو\u0652م\u0650ي|ووب=و\u064fوب|مشاركة=م\u064fش\u064eار\u064eك\u064eة\u064e|الأسرار=ال\u0652أ\u064eس\u0652ر\u064eار|أستطيع=أ\u064eس\u0652ت\u064eط\u0650يع\u064f|التوقف=الت\u0651\u064eو\u064eق\u0651\u064fف\u064e|عن=ع\u064eن\u0650|الابتسام=ال\u0652ا\u0650ب\u0652ت\u0650س\u064eام|بسبب=ب\u0650س\u064eب\u064eب\u0650|المشروب=ال\u0652م\u064eش\u0652ر\u064fوب|أعشق=أ\u064eع\u0652ش\u064eق\u064f|كثيرا=ك\u064eث\u0650ير\u064bا|حبيبي=ح\u064eب\u0650يب\u0650ي|أعترف=أ\u064eع\u0652ت\u064eر\u0650ف\u064f|بحبي=ب\u0650ح\u064fب\u0651\u0650ي|رائعا=ر\u064eائ\u0650ع\u064bا|ضعفا=ض\u064eع\u0652ف\u064bا|الحياة=ال\u0652ح\u064eي\u064eاة\u064f|رائعة=ر\u064eائ\u0650ع\u064eة\u064c|يبدأ=ي\u064eب\u0652د\u064eأ\u064f|التشغيل=الت\u0651\u064eش\u0652غ\u0650يل|مجرد=م\u064fج\u064eر\u0651\u064eد\u064f|يسعدني=ي\u064fس\u0652ع\u0650د\u064fن\u0650ي|انتظرني=ا\u0650ن\u0652ت\u064eظ\u0650ر\u0652ن\u0650ي|المخرج=ال\u0652م\u064eخ\u0652ر\u064eج|البطارية=ال\u0652ب\u064eط\u0651\u064eار\u0650ي\u0651\u064eة|فارغة=ف\u064eار\u0650غ\u064eة|ضعه=ض\u064eع\u0652ه\u064f|واهرب=و\u064eاه\u0652ر\u064eب\u0652|المزيد=ال\u0652م\u064eز\u0650يد|من=م\u0650ن\u0652|المال=ال\u0652م\u064eال|تأخذ=ت\u064eأ\u0652خ\u064fذ\u0652|هذا=ه\u064e\u0670ذ\u064eا|هذه=ه\u064eذ\u0650ه\u0650|ذلك=ذ\u064e\u0670ل\u0650ك\u064e|توقف=ت\u064eو\u064eق\u0651\u064eف\u0652|توقفي=ت\u064eو\u064eق\u0651\u064eف\u0650ي|توقفوا=ت\u064eو\u064eق\u0651\u064eف\u064fوا|انتظروا=ا\u0650ن\u0652ت\u064eظ\u0650ر\u064fوا|تعالوا=ت\u064eع\u064eال\u064eو\u0652ا|اتبعني=ا\u0650ت\u0652ب\u064eع\u0652ن\u0650ي|اتبعوني=ا\u0650ت\u0652ب\u064eع\u064fون\u0650ي|اهربوا=ا\u0650ه\u0652ر\u064eب\u064fوا|ارجع=ا\u0650ر\u0652ج\u0650ع\u0652|اسمع=ا\u0650س\u0652م\u064eع\u0652|اسمعني=ا\u0650س\u0652م\u064eع\u0652ن\u0650ي|انظر=ا\u064fن\u0652ظ\u064fر\u0652|انظروا=ا\u064fن\u0652ظ\u064fر\u064fوا|أسمع=أ\u064eس\u0652م\u064eع\u0652|أرى=أ\u064eر\u064eى|اسكت=ا\u064fس\u0652ك\u064fت\u0652|بهدوء=ب\u0650ه\u064fد\u064fوء|صوت=ص\u064eو\u0652ت|الصوت=الص\u0651\u064eو\u0652ت|وراءك=و\u064eر\u064eاء\u064eك\u064e|قريب=ق\u064eر\u0650يب|بعيد=ب\u064eع\u0650يد|اليمين=ال\u0652ي\u064eم\u0650ين|اليسار=ال\u0652ي\u064eس\u064eار|الداخل=الد\u0651\u064eاخ\u0650ل|الخارج=ال\u0652خ\u064eار\u0650ج|هيا=ه\u064eي\u0651\u064eا|الآن=ال\u0652آن|الان=ال\u0652آن|نحتاج=ن\u064eح\u0652ت\u064eاج|أحتاج=أ\u064eح\u0652ت\u064eاج|احتاج=أ\u064eح\u0652ت\u064eاج|نريد=ن\u064fر\u0650يد|أريد=أ\u064fر\u0650يد|اريد=أ\u064fر\u0650يد|أينك=أ\u064eي\u0652ن\u064eك\u064e|اينك=أ\u064eي\u0652ن\u064eك\u064e|لماذا=ل\u0650م\u064eاذ\u064eا|ماذا=م\u064eاذ\u064eا|جاهز=ج\u064eاه\u0650ز|جاهزون=ج\u064eاه\u0650ز\u064fون|لنذهب=ل\u0650ن\u064eذ\u0652ه\u064eب\u0652|انتهى=ا\u0650ن\u0652ت\u064eه\u064eى|انتهينا=ا\u0650ن\u0652ت\u064eه\u064eي\u0652ن\u064eا|ممتاز=م\u064fم\u0652ت\u064eاز|آسف=آس\u0650ف|اسف=آس\u0650ف|معك=م\u064eع\u064eك\u064e|معنا=م\u064eع\u064eن\u064eا|عدو=ع\u064eد\u064fو\u0651|أعداء=أ\u064eع\u0652د\u064eاء|وحوش=و\u064fح\u064fوش|فريق=ف\u064eر\u0650يق|صديق=ص\u064eد\u0650يق|رفيق=ر\u064eف\u0650يق|لاعب=ل\u064eاع\u0650ب|اللاعب=الل\u0651\u064eاع\u0650ب|غرفة=غ\u064fر\u0652ف\u064eة|الغرفة=ال\u0652غ\u064fر\u0652ف\u064eة|طريق=ط\u064eر\u0650يق|مخرج=م\u064eخ\u0652ر\u064eج|مصعد=م\u0650ص\u0652ع\u064eد|جدار=ج\u0650د\u064eار|حائط=ح\u064eائ\u0650ط|مفتاح=م\u0650ف\u0652ت\u064eاح|حقيبة=ح\u064eق\u0650يب\u064eة|مصباح=م\u0650ص\u0652ب\u064eاح|ثقيل=ث\u064eق\u0650يل|خفيف=خ\u064eف\u0650يف|فارغ=ف\u064eار\u0650غ|ممتلئ=م\u064fم\u0652ت\u064eل\u0650ئ|مكسور=م\u064eك\u0652س\u064fور|مفتوح=م\u064eف\u0652ت\u064fوح|مغلق=م\u064fغ\u0652ل\u064eق|فخ=ف\u064eخ\u0651|أحمر=أ\u064eح\u0652م\u064eر|أزرق=أ\u064eز\u0652ر\u064eق|أخضر=أ\u064eخ\u0652ض\u064eر|أصفر=أ\u064eص\u0652ف\u064eر|ساعدني=س\u064eاع\u0650د\u0652ن\u0650ي|ساعد=س\u064eاع\u0650د\u0652|هناك=ه\u064fن\u064eاك\u064e|هنا=ه\u064fن\u064eا|وحش=و\u064eح\u0652ش|خلفك=خ\u064eل\u0652ف\u064eك\u064e|خلف=خ\u064eل\u0652ف|لا=ل\u064eا|تتحرك=ت\u064eت\u064eح\u064eر\u0651\u064eك\u0652|أحضر=أ\u064eح\u0652ض\u0650ر\u0652|احضر=أ\u064eح\u0652ض\u0650ر\u0652|العربة=ال\u0652ع\u064eر\u064eب\u064eة|عربة=ع\u064eر\u064eب\u064eة|إلى=إ\u0650ل\u064eى|الى=إ\u0650ل\u064eى|شكرا=ش\u064fك\u0652ر\u064bا|شكرا\u064b=ش\u064fك\u0652ر\u064bا|مرحبا=م\u064eر\u0652ح\u064eب\u064bا|نعم=ن\u064eع\u064eم\u0652|انتظر=ا\u0650ن\u0652ت\u064eظ\u0650ر\u0652|اهرب=ا\u0650ه\u0652ر\u064eب\u0652|يمين=ي\u064eم\u0650ين|يسار=ي\u064eس\u064eار|فوق=ف\u064eو\u0652ق|تحت=ت\u064eح\u0652ت|أمامك=أ\u064eم\u064eام\u064eك\u064e|امامك=أ\u064eم\u064eام\u064eك\u064e|الباب=ال\u0652ب\u064eاب|افتح=ا\u0650ف\u0652ت\u064eح\u0652|أغلق=أ\u064eغ\u0652ل\u0650ق\u0652|اغلق=أ\u064eغ\u0652ل\u0650ق\u0652|خذ=خ\u064fذ\u0652|ضع=ض\u064eع\u0652|خطر=خ\u064eط\u064eر|احذر=ا\u0650ح\u0652ذ\u064eر\u0652|بسرعة=ب\u0650س\u064fر\u0652ع\u064eة|ببطء=ب\u0650ب\u064fط\u0652ء|معي=م\u064eع\u0650ي|تعال=ت\u064eع\u064eال\u064e|تعالي=ت\u064eع\u064eال\u0650ي|أنا=أ\u064eن\u064eا|انا=أ\u064eن\u064eا|أنت=أ\u064eن\u0652ت\u064e|نحن=ن\u064eح\u0652ن\u064f|أين=أ\u064eي\u0652ن\u064e|اين=أ\u064eي\u0652ن\u064e|مساعدة=م\u064fس\u064eاع\u064eد\u064eة|مات=م\u064eات\u064e|ميت=م\u064eي\u0651\u0650ت|الوحش=ال\u0652و\u064eح\u0652ش|الصحة=الص\u0651\u0650ح\u0651\u064eة|بطارية=ب\u064eط\u0651\u064eار\u0650ي\u0651\u064eة|سلاح=س\u0650ل\u064eاح|مال=م\u064eال|جيد=ج\u064eي\u0651\u0650د|حسنا=ح\u064eس\u064eن\u064bا");

	private static readonly Dictionary<string, string> thaiReadings = ReadingTable("ละ=lA^9;|ลาก\u0e48อน=lAA^6;kOOn^7;|ก\u0e31น=kAn^6;|ก\u0e48อน=kOOn^7;|นะ=nA^9;|บ\u0e4aายบาย=baAj^9;baAj^6;|เอ\u0e4aะ=e^9;|ต\u0e49อง=tOON^8;|เจ\u0e47บ=tSep^7;|แน\u0e48=n&&^8;|จบเห\u0e48=tSop^7;hee^7;|แสง=s&N^10;|เศร\u0e49า=sAU^8;|แต\u0e48=t&&^7;|จำเป\u0e47น=tSAm^6;pen^6;|ยกเล\u0e34ก=jOk^9;l3k^8;|ทำลาย=thAm^6;lAAj^6;|ต\u0e31วเอง=tUA^6;eN^6;|เธอ=th3^6;|ท\u0e34\u0e49ง=thIN^9;|ไว\u0e49=waI^9;|พวกเขา=phUAk^8;khAU^10;|ท\u0e35ม=thiim^6;|ห\u0e31กหล\u0e31ง=hAk^7;lAN^10;|ท\u0e38ก=thUk^9;|ล\u0e37ม=lUm^6;|ความหว\u0e31ง=khwAAm^6;wAN^10;|หว\u0e31ง=wAN^10;|ร\u0e48วม=rUAm^8;|ทอดท\u0e34\u0e49ง=thOOt^8;thIN^9;|ร\u0e39\u0e49ส\u0e36ก=ruu^9;sUk^7;|หลงทาง=lON^10;thAAN^6;|ทำ=thAm^6;|ผ\u0e34ด=phIt^7;|เช\u0e37\u0e48อ=tShUA^8;|ย\u0e31งไง=jAN^6;NaI^6;|เร\u0e37\u0e48อง=rUAN^8;|ตอน=tOOn^6;|เด\u0e35ยว=dIAw^6;|น\u0e48าจะ=nAA^8;tSA^7;|ร\u0e39\u0e49=ruu^9;|ย\u0e38ต\u0e34ธรรม=jUt^9;tI^7;thAm^6;|ความม\u0e37ด=khwAAm^6;mUUt^8;|โดย=dooj^6;|พ\u0e39ด=phuut^8;|ส\u0e31ก=sAk^7;|คำ=khAm^6;|บอก=bOOk^7;|ห\u0e31น=hAn^10;|บรรท\u0e38ก=bAn^6;thUk^9;|ภายใน=phAAj^6;naI^6;|ทรยศ=thOO^6;rA^9;jOt^9;|ตรวจพบ=trUAt^7;phOp^9;|พลาด=phlAAt^8;|โอ\u0e49=oo^8;|ร\u0e48วมม\u0e37อ=rUAm^8;mUU^6;|จะ=tSA^7;|น\u0e36ก=nUk^9;|ส\u0e39\u0e49=suu^8;|ครอบคร\u0e31ว=khrOOp^8;khrUA^6;|อา=AA^6;|โอ=oo^6;|อ\u0e39=uu^6;|ผ\u0e34ดพลาด=phIt^7;phlAAt^8;|ระบบ=rA^9;bOp^7;|ข\u0e49อ=khOO^8;|ร\u0e49ายแรง=raAj^9;r&N^6;|ขณะ=khA^7;nA^7;|กำล\u0e31ง=kAm^6;lAN^6;|ตก=tOk^7;|ล\u0e49ม=lOm^9;|ต\u0e31ว=tUA^6;|ต\u0e48อ=tOO^7;|ข\u0e36\u0e49น=khUn^8;|หม\u0e38น=mUn^10;|สน\u0e38ก=sA^7;nUk^7;|หน\u0e48อย=nOOj^7;|ส\u0e48าย=sAAj^7;|ห\u0e49าม=hAAm^8;|น\u0e34\u0e48ง=nIN^8;|ย\u0e37น=jUUn^6;|เด\u0e34น=d3n^6;|แม\u0e49=m&&^9;|ก\u0e49าว=kAAw^8;|ตรง=trON^6;|ทำให\u0e49=thAm^6;haI^8;|ห\u0e31วใจ=hUA^10;tSaI^6;|ร\u0e49อง=rOON^9;|บ\u0e35\u0e4aบ=biip^9;|บ\u0e39\u0e4aบ=buup^9;|ท\u0e38กคร\u0e31\u0e49ง=thUk^9;khrAN^9;|ก\u0e47=kOO^8;|ประกาศ=prA^7;kAAt^7;|ล\u0e49มละลาย=lOm^9;lA^9;lAAj^6;|แค\u0e48=kh&&^8;|น\u0e31\u0e48ง=nAN^8;|ก\u0e31บ=kAp^7;|น\u0e48าร\u0e31ก=nAA^8;rAk^9;|แบบ=b&&p^7;|ห\u0e38\u0e48นยนต\u0e4c=hUn^7;jon^6;|ส\u0e38ด=sUt^7;|เลย=l3j^6;|ว\u0e48า=wAA^8;|ไหม=maI^10;|ค\u0e37อ=khUU^6;|น\u0e31กเวท=nAk^9;weet^8;|คน=khon^6;|โปรด=proot^7;|เหล\u0e37อเก\u0e34น=lUA^10;k3n^6;|ค\u0e34ดถ\u0e36ง=khIt^9;thUN^10;|ดาวน\u0e4cโหลด=dAAw^6;loot^7;|อ\u0e31ปเดต=Ap^7;deet^7;|ล\u0e48าส\u0e38ด=lAA^8;sUt^7;|กากา=kAA^6;kAA^6;|ด\u0e34งดอง=dIN^6;dOON^6;|ภาษ\u0e35=phAA^6;sii^10;|ความส\u0e38ข=khwAAm^6;sUk^7;|จ\u0e31ง=tSAN^6;|ญ\u0e35\u0e48ป\u0e38\u0e48น=jii^8;pUn^7;|ความร\u0e39\u0e49ส\u0e36ก=khwAAm^6;ruu^9;sUk^7;|ให\u0e49=haI^8;|รอยย\u0e34\u0e49ม=rOOj^6;jIm^9;|ม\u0e31\u0e48นคง=mAn^8;khON^6;|การ=kAAn^6;|ท\u0e35\u0e48ส\u0e38ด=thii^8;sUt^7;|เหม\u0e37อน=mUAn^10;|ความฝ\u0e31น=khwAAm^6;fAn^10;|อ\u0e31ปเกรด=Ap^7;kreet^7;|ถ\u0e36ง=thUN^10;|ข\u0e35ด=khiit^7;|เต\u0e49น=ten^8;|ท\u0e48า=thAA^8;|ใน=naI^6;|ใจ=tSaI^6;|ห\u0e48าน=hAAn^7;|จอม=tSOOm^6;|เป\u0e34\u0e48น=p3n^7;|จ\u0e31\u0e4aกจ\u0e35\u0e49=tSAk^9;tSii^8;|ว\u0e31นน\u0e35\u0e49=wAn^6;nii^9;|สดใส=sOt^7;saI^10;|ว\u0e39ป=wuup^8;|แบ\u0e48งป\u0e31น=b&N^7;pAn^6;|ความล\u0e31บ=khwAAm^6;lAp^9;|ย\u0e34\u0e49ม=jIm^9;|เพราะ=phrO^9;|ยา=jAA^6;|ขวด=khUAt^7;|จร\u0e34ง=tSIN^6;|ร\u0e31ก=rAk^9;|ท\u0e35\u0e48ร\u0e31ก=thii^8;rAk^9;|สารภาพ=sAAn^10;rA^9;phAAp^8;|ส\u0e38ดยอด=sUt^7;jOOt^8;|คง=khON^6;|อ\u0e48อน=OOn^7;|เป\u0e47น=pen^6;|พ\u0e34เศษ=phI^9;seet^7;|ช\u0e35ว\u0e34ต=tShii^6;wIt^9;|ช\u0e48าง=tShAAN^8;|ว\u0e34เศษ=wI^9;seet^7;|เม\u0e37\u0e48อ=mUA^8;|เร\u0e34\u0e48ม=r3m^8;|ทำงาน=thAm^6;NAAn^6;|ช\u0e48วยฉ\u0e31น=tShUAj^8;tShAn^10;|ตาม=tAAm^6;|หย\u0e34บ=jIp^7;|อยาก=jAAk^7;|น\u0e31\u0e49น=nAn^9;|น\u0e35\u0e49=nii^9;|วาง=wAAN^6;|อย\u0e48าขย\u0e31บ=jAA^7;khA^7;jAp^7;|หน\u0e35=nii^10;|กล\u0e31บ=klAp^7;|มาน\u0e35\u0e48=mAA^6;nii^8;|พร\u0e49อม=phrOOm^9;|แล\u0e49ว=l&&w^9;|ย\u0e31ง=jAN^6;|หมด=mOt^7;|พอ=phOO^6;|อ\u0e35ก=iik^7;|ด\u0e39=duu^6;|ฟ\u0e31ง=fAN^6;|เส\u0e35ยง=sIAN^10;|เง\u0e35ยบ=NIap^8;|อ\u0e31นตราย=An^6;tA^7;rAAj^6;|ปลอดภ\u0e31ย=plOOt^7;phaI^6;|หน\u0e31ก=nAk^7;|เบา=bAU^6;|แตก=t&&k^7;|พ\u0e31ง=phAN^6;|ระเบ\u0e34ด=rA^9;b3t^7;|ไฟ=faI^6;|น\u0e49ำ=nAAm^9;|ห\u0e49อง=hOON^8;|ออก=OOk^7;|ทาง=thAAN^6;|ข\u0e49างบน=khAAN^8;bOn^6;|ข\u0e49างล\u0e48าง=khAAN^8;lAAN^8;|ตรงน\u0e35\u0e49=trON^6;nii^9;|ตรงน\u0e31\u0e49น=trON^6;nAn^9;|ขอโทษ=khOO^10;thOOt^8;|ด\u0e35=dii^6;|มาก=mAAk^8;|เห\u0e47น=hen^10;|หา=hAA^10;|เจอ=tS3^6;|เก\u0e47บ=kep^7;|ซ\u0e37\u0e49อ=sUU^9;|ขาย=khAAj^10;|ศ\u0e39นย=suuN^10;|ศ\u0e39นย\u0e4c=suuN^10;|หน\u0e36\u0e48ง=nUN^7;|สอง=sOON^10;|สาม=sAAm^10;|ส\u0e35\u0e48=sii^7;|ห\u0e49า=hAA^8;|หก=hOk^7;|เจ\u0e47ด=tSet^7;|แปด=p&&t^7;|เก\u0e49า=kAU^8;|ส\u0e34บ=sIp^7;|ย\u0e35\u0e48=jii^8;|เอ\u0e47ด=et^7;|ร\u0e49อย=rOOj^9;|พ\u0e31น=phAn^6;|หม\u0e37\u0e48น=mUn^7;|แสน=s&&n^10;|ล\u0e49าน=lAAn^9;|ช\u0e48วย=tShUAj^8;|ด\u0e49วย=dUAj^8;|ม\u0e35=mii^6;|ป\u0e35ศาจ=pii^6;sAAt^7;|อย\u0e39\u0e48=juu^7;|ข\u0e49าง=khAAN^8;|หล\u0e31ง=lAN^10;|ค\u0e38ณ=khUn^6;|อย\u0e48า=jAA^7;|ขย\u0e31บ=khA^7;jAp^7;|เอา=AU^6;|รถ=rOt^9;|เข\u0e47น=khen^10;|มา=mAA^6;|ม\u0e48า=mAA^8;|ม\u0e49า=mAA^9;|หมา=mAA^10;|ท\u0e35\u0e48=thii^8;|น\u0e35\u0e48=nii^8;|เข\u0e49า=khAU^8;|ข\u0e49าว=khAAw^8;|ไป=paI^6;|หย\u0e38ด=jUt^7;|รอ=rOO^6;|ว\u0e34\u0e48ง=wIN^8;|เร\u0e47ว=rew^6;|ช\u0e49า=tShAA^9;|ระว\u0e31ง=rA^9;wAN^6;|ซ\u0e49าย=sAAj^9;|ขวา=khwAA^10;|หน\u0e49า=nAA^8;|ประต\u0e39=prA^7;tuu^6;|เป\u0e34ด=p3t^7;|ป\u0e34ด=pIt^7;|ตาย=tAAj^6;|ไม\u0e48=maI^8;|ได\u0e49=dAAj^8;|ใช\u0e48=tShaI^8;|คร\u0e31บ=khrAp^9;|ค\u0e48ะ=khA^8;|ขอบค\u0e38ณ=khOOp^7;khUn^6;|สว\u0e31สด\u0e35=sA^7;wAt^7;dii^6;|เง\u0e34น=N3n^6;|เพ\u0e37\u0e48อน=ph3An^8;|ของ=khOON^10;|ฉ\u0e31น=tShAn^10;|เรา=rAU^6;|อะไร=A^7;raI^6;|ทำไม=thAm^6;maI^6;|ไหน=naI^10;");

	private static readonly string[] japaneseInflectionRows = "うわいえおっ くかきけこい ぐがぎげごい すさしせそし つたちてとっ ぬなにねのん ぶばびべぼん むまみめもん るらりれろっ".Split(' ');

	private static readonly string[] japanesePoliteEndings = "ます ました ません ましょう たい たかった たくない たくなかった たければ ながら".Split(' ');

	private static readonly string[] japaneseNegativeEndings = "ない なかった なく なくて ないで なければ".Split(' ');

	private static readonly string[] japaneseIchidanEndings = "る ます ました ません ましょう ない なかった なく なければ て た れば よう".Split(' ');

	private static Dictionary<char, string> thaiConsonants;

	private static Dictionary<char, string> thaiVowels;

	private static Dictionary<char, string> arabicLetters;

	public static bool LocaleSupported(string localeCode)
	{
		return SupportedLocaleCodeGet(localeCode) != null;
	}

	public static string LocaleCodeGet(string localeCode)
	{
		return SupportedLocaleCodeGet(localeCode) ?? "en-US";
	}

	private static string SupportedLocaleCodeGet(string localeCode)
	{
		if (string.IsNullOrWhiteSpace(localeCode))
		{
			return null;
		}
		switch (localeCode.Trim().Replace('_', '-').ToLowerInvariant())
		{
		case "en":
		case "en-us":
			return "en-US";
		case "sv":
		case "sv-se":
			return "sv-SE";
		case "da":
		case "da-dk":
			return "da-DK";
		case "fi":
		case "fi-fi":
			return "fi-FI";
		case "fr":
		case "fr-fr":
			return "fr-FR";
		case "de":
		case "de-de":
			return "de-DE";
		case "it":
		case "it-it":
			return "it-IT";
		case "es-es":
			return "es-ES";
		case "es":
		case "es-419":
			return "es-419";
		case "pt":
		case "pt-br":
			return "pt-BR";
		case "pt-pt":
			return "pt-PT";
		case "pl":
		case "pl-pl":
			return "pl-PL";
		case "ru":
		case "ru-ru":
			return "ru-RU";
		case "uk":
		case "uk-ua":
			return "uk-UA";
		case "tr":
		case "tr-tr":
			return "tr-TR";
		case "ja":
		case "ja-jp":
			return "ja-JP";
		case "ko":
		case "ko-kr":
			return "ko-KR";
		case "zh":
		case "zh-cn":
			return "zh-CN";
		case "zh-tw":
			return "zh-TW";
		case "th":
		case "th-th":
			return "th-TH";
		case "ar":
		case "ar-001":
			return "ar-001";
		default:
			return null;
		}
	}

	public static bool TryGetPhonemes(string _word, string _localeCode, out string _phonemes)
	{
		bool num = TryGetPhonemeChunks(_word, _localeCode, out _phonemes);
		if (num)
		{
			_phonemes = _phonemes.Replace(",", "");
		}
		return num;
	}

	public static IEnumerable<string> SpokenTextElements(string _text)
	{
		int _length;
		for (int _index = 0; _index < _text.Length; _index += _length)
		{
			_length = SpokenTextElementLength(_text, _index);
			yield return _text.Substring(_index, _length);
		}
	}

	public static int SpokenTextElementLength(string _text, int _index)
	{
		int num = StringInfo.GetNextTextElement(_text, _index).Length;
		int num2 = (char.IsSurrogatePair(_text, _index) ? char.ConvertToUtf32(_text, _index) : _text[_index]);
		bool flag = num2 >= 127462 && num2 <= 127487 && num == 2;
		bool flag2 = _text[_index + num - 1] == '\u200d';
		while (_index + num < _text.Length)
		{
			int index = _index + num;
			int num3 = ((!char.IsSurrogatePair(_text, index)) ? 1 : 2);
			int num4 = ((num3 == 2) ? char.ConvertToUtf32(_text, index) : _text[index]);
			UnicodeCategory unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(_text, index);
			bool flag3 = unicodeCategory == UnicodeCategory.NonSpacingMark || unicodeCategory == UnicodeCategory.SpacingCombiningMark || unicodeCategory == UnicodeCategory.EnclosingMark || (num4 >= 127995 && num4 <= 127999) || (num4 >= 917536 && num4 <= 917631) || (num4 >= 917760 && num4 <= 917999);
			if (flag && num4 >= 127462 && num4 <= 127487)
			{
				num += num3;
				flag = false;
				continue;
			}
			if (!((num4 == 8205) | flag3) && (!flag2 || char.IsWhiteSpace(_text, index) || char.IsControl(_text, index)))
			{
				break;
			}
			num += num3;
			flag2 = num4 == 8205;
		}
		return num;
	}

	public static bool TryGetApproximatePhonemes(string _word, string _localeCode, out string _phonemes)
	{
		if (TryGetPhonemes(_word, _localeCode, out _phonemes))
		{
			return true;
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (string item in SpokenTextElements(NormalizeSpokenText(_word)))
		{
			if (TryGetPhonemes(item, _localeCode, out var _phonemes2) || LetterHasSilentRule(item, _localeCode))
			{
				stringBuilder.Append(item);
				continue;
			}
			_phonemes2 = item.Normalize(NormalizationForm.FormD);
			foreach (char c2 in _phonemes2)
			{
				if (char.GetUnicodeCategory(c2) != UnicodeCategory.NonSpacingMark)
				{
					if (c2 < 'A' || (c2 > 'Z' && c2 < 'a') || c2 > 'z')
					{
						return false;
					}
					stringBuilder.Append(c2);
				}
			}
		}
		if (stringBuilder.Length > 0 && stringBuilder.ToString() != _word)
		{
			return TryGetPhonemes(stringBuilder.ToString(), _localeCode, out _phonemes);
		}
		return false;
	}

	private static List<string> GetLetterPhonemeParts(string _word, string _localeCode)
	{
		List<string> list = new List<string>();
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = new StringBuilder();
		foreach (string item in SpokenTextElements(_word))
		{
			if (TryGetApproximatePhonemes(item, _localeCode, out var _phonemes) || LetterHasSilentRule(item, _localeCode))
			{
				stringBuilder.Append(item);
				stringBuilder2.Append(_phonemes);
				continue;
			}
			if (stringBuilder.Length > 0)
			{
				list.Add(TryGetApproximatePhonemes(stringBuilder.ToString(), _localeCode, out var _phonemes2) ? _phonemes2 : stringBuilder2.ToString());
				stringBuilder.Clear();
				stringBuilder2.Clear();
			}
			list.Add(null);
		}
		if (stringBuilder.Length > 0)
		{
			list.Add(TryGetApproximatePhonemes(stringBuilder.ToString(), _localeCode, out var _phonemes3) ? _phonemes3 : stringBuilder2.ToString());
		}
		foreach (string item2 in list)
		{
			if (item2 != null)
			{
				return list;
			}
		}
		return null;
	}

	private static bool LetterHasSilentRule(string _text, string _localeCode)
	{
		LanguageRuleSet languageRuleSet = FindLanguage(_text, _localeCode);
		if (languageRuleSet == null)
		{
			return false;
		}
		string text = CleanWord(_text);
		if (text.Length != 1)
		{
			return false;
		}
		PhonemeRule[] rules = languageRuleSet.rules;
		for (int i = 0; i < rules.Length; i++)
		{
			PhonemeRule phonemeRule = rules[i];
			if (phonemeRule.letters == text && phonemeRule.phonemes.Length == 0)
			{
				return true;
			}
		}
		return false;
	}

	public static bool KnownWordContinues(string _text, int _index, int _length, string _localeCode)
	{
		string text = LocaleCodeGet(_localeCode);
		Dictionary<string, string> dictionary = ((text == "ja-JP") ? japaneseReadings : (text.StartsWith("zh", StringComparison.Ordinal) ? chineseReadings : ((text == "th-TH") ? thaiReadings : null)));
		if (dictionary == null || _index < 0 || _index >= _text.Length)
		{
			return false;
		}
		if (text == "ja-JP")
		{
			if (TryJapaneseWordReading(NormalizeSpokenText(_text.Substring(_index, Math.Min(16, _text.Length - _index))), 0, out var _, out var _length2))
			{
				return _length2 > _length;
			}
			return false;
		}
		for (int num = Math.Min(16, _text.Length - _index); num > _length; num--)
		{
			string text2 = NormalizeSpokenText(_text.Substring(_index, num));
			if (text2.Length > _length && dictionary.ContainsKey(text2))
			{
				return true;
			}
		}
		return false;
	}

	public static List<string> GetReadablePhonemeParts(string _word, string _localeCode)
	{
		_word = ExpandKanaRepetition(NormalizeSpokenText(_word));
		bool flag = ContainsKana(_word) || LocaleCodeGet(_localeCode) == "ja-JP";
		if ((!flag && !LocaleCodeGet(_localeCode).StartsWith("zh", StringComparison.Ordinal)) || (!ContainsHan(_word) && !ContainsKana(_word)))
		{
			return GetLetterPhonemeParts(_word, _localeCode);
		}
		if (kanaSyllables == null)
		{
			BuildJapanese();
		}
		Dictionary<string, string> dictionary = (flag ? japaneseReadings : chineseReadings);
		List<string> list = new List<string>();
		int num = 0;
		int num2 = 0;
		while (num2 < _word.Length)
		{
			int _length = 0;
			string _reading;
			if (flag)
			{
				TryJapaneseWordReading(_word, num2, out _reading, out _length);
			}
			else
			{
				_length = Math.Min(16, _word.Length - num2);
				while (_length > 0 && !dictionary.ContainsKey(_word.Substring(num2, _length)))
				{
					_length--;
				}
			}
			if (_length == 0)
			{
				if (flag)
				{
					TryJapaneseCharacterReading(_word, num2, out _reading, out _length);
				}
				else
				{
					TryChineseCharacterReading(_word, num2, LocaleCodeGet(_localeCode) == "zh-TW", out _reading, out _length);
				}
			}
			char c2 = KatakanaToHiragana(_word[num2]);
			if (((_length == 0) & flag) && (kanaSyllables.ContainsKey(c2) || c2 == 'ん' || c2 == 'っ' || c2 == 'ー'))
			{
				_length = 1;
			}
			if (_length > 0)
			{
				num2 += _length;
				continue;
			}
			if (num2 > num)
			{
				list.Add(TryGetPhonemes(_word.Substring(num, num2 - num), _localeCode, out var _phonemes) ? _phonemes : null);
			}
			list.Add(null);
			num2 += SpokenTextElementLength(_word, num2);
			num = num2;
		}
		if (num2 > num)
		{
			list.Add(TryGetPhonemes(_word.Substring(num), _localeCode, out var _phonemes2) ? _phonemes2 : null);
		}
		return list;
	}

	private static bool TryGetPhonemeChunks(string _word, string _localeCode, out string _phonemes)
	{
		_phonemes = null;
		if (string.IsNullOrEmpty(_word))
		{
			return false;
		}
		_word = NormalizeSpokenText(_word);
		if (!string.IsNullOrEmpty(_localeCode) && _localeCode.StartsWith("tr", StringComparison.OrdinalIgnoreCase))
		{
			_word = _word.Replace('İ', 'i').Replace('I', 'ı');
		}
		if (languages == null)
		{
			BuildLanguages();
		}
		if (ContainsKana(_word) || (ContainsHan(_word) && LocaleCodeGet(_localeCode) == "ja-JP"))
		{
			_phonemes = PhonemesJapanese(_word);
			return !string.IsNullOrEmpty(_phonemes);
		}
		if (ContainsHangul(_word))
		{
			_phonemes = PhonemesKorean(_word);
			return !string.IsNullOrEmpty(_phonemes);
		}
		if (ContainsThaiScript(_word))
		{
			_phonemes = PhonemesThai(_word);
			return !string.IsNullOrEmpty(_phonemes);
		}
		if (ContainsArabicScript(_word))
		{
			_phonemes = PhonemesArabic(_word);
			return !string.IsNullOrEmpty(_phonemes);
		}
		if (ContainsHan(_word) && LocaleCodeGet(_localeCode).StartsWith("zh", StringComparison.Ordinal))
		{
			_phonemes = ReadChinese(_word, _localeCode);
			return !string.IsNullOrEmpty(_phonemes);
		}
		LanguageRuleSet languageRuleSet = FindLanguage(_word, _localeCode);
		if (languageRuleSet == null)
		{
			return false;
		}
		string text = CleanWord(_word);
		if (text.Length == 0)
		{
			return false;
		}
		bool flag = false;
		bool flag2 = false;
		string text2 = text;
		foreach (char num in text2)
		{
			if (char.IsDigit(num))
			{
				flag = true;
			}
			if (!char.IsDigit(num))
			{
				flag2 = true;
			}
		}
		if (flag & flag2)
		{
			return false;
		}
		if (flag)
		{
			if (_word.Trim().TrimEnd('.', ',', ';', '!', '?', ':', '…') != text)
			{
				return false;
			}
			return TryGetNumberPhonemes(text, languageRuleSet, out _phonemes);
		}
		_phonemes = WordPhonemes(text, languageRuleSet);
		return !string.IsNullOrEmpty(_phonemes);
	}

	private static LanguageRuleSet FindLanguage(string _word, string _localeCode)
	{
		if (ContainsCyrillic(_word))
		{
			if (ContainsUkrainianLetters(_word))
			{
				return languages["uk"];
			}
			if (!string.IsNullOrEmpty(_localeCode) && _localeCode.StartsWith("uk", StringComparison.OrdinalIgnoreCase))
			{
				return languages["uk"];
			}
			return languages["ru"];
		}
		if (string.IsNullOrEmpty(_localeCode))
		{
			return null;
		}
		if (languages.TryGetValue(_localeCode, out var value))
		{
			return value;
		}
		int num = _localeCode.IndexOf('-');
		string key = ((num < 0) ? _localeCode : _localeCode.Substring(0, num));
		if (languages.TryGetValue(key, out value))
		{
			return value;
		}
		return null;
	}

	private static string WordPhonemes(string _word, LanguageRuleSet _language)
	{
		int num = -1;
		if (_word.IndexOf('\u0301') >= 0)
		{
			int num2 = -1;
			string text = _word;
			foreach (char c2 in text)
			{
				if ("аеёиоуыэюяєії".IndexOf(c2) >= 0)
				{
					num2++;
				}
				if (c2 == '\u0301' && _language.wordStress != null)
				{
					num = num2;
				}
			}
			_word = _word.Replace("\u0301", "");
		}
		if (_language.wordExceptions.TryGetValue(_word, out var value))
		{
			if (num >= 0)
			{
				return ApplyWordStress(_word, value.Replace("'", ""), _language, num);
			}
			return value;
		}
		if (TryFrenchPluralPhonemes(_word, _language, out value))
		{
			return value;
		}
		if (ContainsKana(_word))
		{
			return PhonemesJapanese(_word);
		}
		if (ContainsHangul(_word))
		{
			return PhonemesKorean(_word);
		}
		value = WordToPhonemes(_word, _language);
		return ApplyWordStress(_word, value, _language, num);
	}

	private static Dictionary<string, int> StressTable(string _words)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
		string[] array = _words.Split(' ');
		foreach (string text in array)
		{
			int num = -1;
			int num2 = -1;
			string text2 = text;
			foreach (char c2 in text2)
			{
				if ("аеёиоуыэюяєії".IndexOf(c2) >= 0)
				{
					num++;
				}
				if (c2 == '\u0301' || c2 == 'ё')
				{
					num2 = num;
				}
			}
			if (num2 >= 0)
			{
				dictionary[text.Replace("\u0301", "")] = num2;
			}
		}
		return dictionary;
	}

	private static bool TryGetWordStress(string _word, LanguageRuleSet _language, out int _stress)
	{
		_stress = -1;
		if (_language.wordStress == null)
		{
			return false;
		}
		if (_language.wordStress.TryGetValue(_word, out _stress))
		{
			return true;
		}
		string[] array = new string[8] { "робо", "анти", "микро", "мікро", "макро", "супер", "гипер", "гіпер" };
		foreach (string text in array)
		{
			if (!_word.StartsWith(text, StringComparison.Ordinal) || !_language.wordStress.TryGetValue(_word.Substring(text.Length), out _stress))
			{
				continue;
			}
			string text2 = text;
			foreach (char value in text2)
			{
				if ("аеёиоуыэюяєії".IndexOf(value) >= 0)
				{
					_stress++;
				}
			}
			return true;
		}
		return false;
	}

	private static string ApplyWordStress(string _cleanWord, string _phonemes, LanguageRuleSet _language, int _explicitStress = -1)
	{
		if (string.IsNullOrEmpty(_phonemes) || _phonemes.IndexOf('\'') >= 0)
		{
			return _phonemes;
		}
		List<int> list = new List<int>();
		for (int i = 0; i < _phonemes.Length; i++)
		{
			if ("aAeEiIoOuUV&@03".IndexOf(_phonemes[i]) < 0)
			{
				continue;
			}
			list.Add(i);
			if (i + 1 >= _phonemes.Length)
			{
				continue;
			}
			string text = _phonemes.Substring(i, 2);
			if (_phonemes[i] != _phonemes[i + 1])
			{
				switch (text)
				{
				default:
					if (_language.stress != StressRule.Portuguese)
					{
						continue;
					}
					switch (text)
					{
					case "&I":
					case "eU":
					case "iU":
					case "uI":
						break;
					default:
						continue;
					}
					break;
				case "aI":
				case "eI":
				case "oI":
				case "aU":
				case "@U":
					break;
				}
			}
			i++;
		}
		if (list.Count == 0)
		{
			return _phonemes;
		}
		int _stress = _explicitStress;
		if (_stress < 0 && !TryGetWordStress(_cleanWord, _language, out _stress))
		{
			_stress = -1;
		}
		if (_stress < 0)
		{
			int num = 0;
			switch (_language.stress)
			{
			case StressRule.First:
				_stress = 0;
				break;
			case StressRule.Penultimate:
				num = 2;
				break;
			case StressRule.Final:
				num = 1;
				break;
			case StressRule.Spanish:
			{
				char value = _cleanWord[_cleanWord.Length - 1];
				num = (("aeiouü".IndexOf(value) < 0 && ("ns".IndexOf(value) < 0 || _cleanWord.Length <= 1 || "aeiouü".IndexOf(_cleanWord[_cleanWord.Length - 2]) < 0)) ? 1 : 2);
				break;
			}
			case StressRule.Portuguese:
			{
				string text2 = _cleanWord.TrimEnd('s');
				num = ((text2.EndsWith("ão", StringComparison.Ordinal) || text2.EndsWith("ãe", StringComparison.Ordinal) || text2.EndsWith("õe", StringComparison.Ordinal) || text2.EndsWith("ã", StringComparison.Ordinal)) ? 1 : ((!text2.EndsWith("a", StringComparison.Ordinal) && !text2.EndsWith("e", StringComparison.Ordinal) && !text2.EndsWith("o", StringComparison.Ordinal) && !_cleanWord.EndsWith("am", StringComparison.Ordinal) && !_cleanWord.EndsWith("em", StringComparison.Ordinal) && !_cleanWord.EndsWith("ens", StringComparison.Ordinal)) ? 1 : 2));
				break;
			}
			case StressRule.Italian:
				num = ((_cleanWord.EndsWith("abile", StringComparison.Ordinal) || _cleanWord.EndsWith("abili", StringComparison.Ordinal) || _cleanWord.EndsWith("ibile", StringComparison.Ordinal) || _cleanWord.EndsWith("ibili", StringComparison.Ordinal) || _cleanWord.EndsWith("issimo", StringComparison.Ordinal) || _cleanWord.EndsWith("issima", StringComparison.Ordinal) || _cleanWord.EndsWith("issimi", StringComparison.Ordinal) || _cleanWord.EndsWith("issime", StringComparison.Ordinal)) ? 3 : 2);
				break;
			}
			if (num > 0)
			{
				_stress = Math.Max(0, list.Count - num);
			}
		}
		if (_stress < 0 || _stress >= list.Count)
		{
			return _phonemes;
		}
		StringBuilder stringBuilder = new StringBuilder(_phonemes);
		if (_language.reduceUnstressedO)
		{
			for (int j = 0; j < list.Count; j++)
			{
				if (j != _stress && stringBuilder[list[j]] == 'o')
				{
					stringBuilder[list[j]] = 'A';
				}
			}
		}
		stringBuilder.Insert(list[_stress], "'");
		return stringBuilder.ToString();
	}

	public static string NormalizeSpokenText(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		bool flag = false;
		for (int i = 0; i < text.Length; i++)
		{
			char c2 = text[i];
			if (char.IsHighSurrogate(c2))
			{
				if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
				{
					int num = char.ConvertToUtf32(text, i);
					if (num >= 917760 && num <= 917999)
					{
						i++;
						continue;
					}
					stringBuilder.Append(c2);
					stringBuilder.Append(text[++i]);
				}
			}
			else
			{
				if ((c2 >= '\ufe00' && c2 <= '\ufe0f') || char.IsLowSurrogate(c2))
				{
					continue;
				}
				switch (c2)
				{
				case '\ufdd0':
				case '\ufdd1':
				case '\ufdd2':
				case '\ufdd3':
				case '\ufdd4':
				case '\ufdd5':
				case '\ufdd6':
				case '\ufdd7':
				case '\ufdd8':
				case '\ufdd9':
				case '\ufdda':
				case '\ufddb':
				case '\ufddc':
				case '\ufddd':
				case '\ufdde':
				case '\ufddf':
				case '\ufde0':
				case '\ufde1':
				case '\ufde2':
				case '\ufde3':
				case '\ufde4':
				case '\ufde5':
				case '\ufde6':
				case '\ufde7':
				case '\ufde8':
				case '\ufde9':
				case '\ufdea':
				case '\ufdeb':
				case '\ufdec':
				case '\ufded':
				case '\ufdee':
				case '\ufdef':
				case '\ufffe':
				case '\uffff':
					continue;
				}
				if (char.GetUnicodeCategory(c2) == UnicodeCategory.Format && c2 != '\u200d')
				{
					continue;
				}
				if (((c2 >= '\uff00' && c2 <= '\uffef') || (c2 >= 'ﭐ' && c2 <= '﷿') || (c2 >= 'ﹰ' && c2 <= '\ufeff') || (c2 >= '\u3130' && c2 <= '\u318f')) && (c2 < '０' || c2 > '９'))
				{
					flag = true;
				}
				if (c2 >= 'ﾡ' && c2 <= 'ﾾ')
				{
					c2 = (char)(12593 + c2 - 65441);
				}
				else if (c2 >= 'ￂ' && c2 <= 'ￇ')
				{
					c2 = (char)(12623 + c2 - 65474);
				}
				else if (c2 >= 'ￊ' && c2 <= 'ￏ')
				{
					c2 = (char)(12629 + c2 - 65482);
				}
				else if (c2 >= 'ￒ' && c2 <= 'ￗ')
				{
					c2 = (char)(12635 + c2 - 65490);
				}
				else if (c2 >= 'ￚ' && c2 <= 'ￜ')
				{
					c2 = (char)(12641 + c2 - 65498);
				}
				else
				{
					switch (c2)
					{
					case 'ﻭ':
					case 'ﻮ':
						c2 = 'و';
						break;
					case 'ﻯ':
					case 'ﻰ':
						c2 = 'ى';
						break;
					}
				}
				if ((c2 == '\u309b' || c2 == '\u309c') && stringBuilder.Length > 0 && stringBuilder[stringBuilder.Length - 1] >= '\u3040' && stringBuilder[stringBuilder.Length - 1] <= 'ヿ')
				{
					string text2 = (stringBuilder[stringBuilder.Length - 1] + ((c2 == '\u309b') ? "\u3099" : "\u309a")).Normalize(NormalizationForm.FormC);
					if (text2.Length == 1)
					{
						stringBuilder[stringBuilder.Length - 1] = text2[0];
						continue;
					}
				}
				if (c2 >= '⼀' && c2 <= '⿕')
				{
					stringBuilder.Append(c2.ToString().Normalize(NormalizationForm.FormKC));
				}
				else if (c2 == '〇' || char.GetUnicodeCategory(c2) == UnicodeCategory.DecimalDigitNumber)
				{
					stringBuilder.Append((char)(48 + (int)char.GetNumericValue(c2)));
				}
				else
				{
					stringBuilder.Append(c2);
				}
			}
		}
		return stringBuilder.ToString().Replace('’', '\'').Replace('ʼ', '\'')
			.Normalize((!flag) ? NormalizationForm.FormC : NormalizationForm.FormKC);
	}

	private static string CleanWord(string _word)
	{
		StringBuilder stringBuilder = new StringBuilder(_word.Length);
		string text = _word.Replace('ẞ', 'ß').ToLowerInvariant();
		foreach (char c2 in text)
		{
			if (c2 >= '０' && c2 <= '９')
			{
				stringBuilder.Append((char)(48 + (c2 - 65296)));
			}
			else if (char.IsLetter(c2) || char.IsDigit(c2) || (c2 == '\u0301' && stringBuilder.Length > 0 && "аеёиоуыэюяєії".IndexOf(stringBuilder[stringBuilder.Length - 1]) >= 0))
			{
				stringBuilder.Append(c2);
			}
		}
		return stringBuilder.ToString();
	}

	private static string WordToPhonemes(string _word, LanguageRuleSet _language)
	{
		StringBuilder stringBuilder = new StringBuilder(_word.Length * 3);
		int num = 0;
		while (num < _word.Length)
		{
			if (_language.stress == StressRule.Spanish)
			{
				char c2 = SpanishGlide(_word, num);
				if (c2 != 0)
				{
					if (stringBuilder.Length > 0)
					{
						stringBuilder.Append(',');
					}
					stringBuilder.Append(c2);
					num++;
					continue;
				}
			}
			bool flag = false;
			PhonemeRule[] rules = _language.rules;
			for (int i = 0; i < rules.Length; i++)
			{
				PhonemeRule rule = rules[i];
				if (!RuleMatches(rule, _word, num, _language))
				{
					continue;
				}
				if (rule.phonemes.Length > 0)
				{
					if (stringBuilder.Length > 0)
					{
						stringBuilder.Append(',');
					}
					stringBuilder.Append(rule.phonemes);
				}
				num += rule.letters.Length;
				flag = true;
				break;
			}
			if (!flag)
			{
				return "";
			}
		}
		return stringBuilder.ToString();
	}

	private static char SpanishGlide(string _word, int _index)
	{
		char c2 = _word[_index];
		int num = _index - 1;
		int num2 = _index + 1;
		if (num >= 0 && _word[num] == 'h')
		{
			num--;
		}
		if (num2 < _word.Length && _word[num2] == 'h')
		{
			num2++;
		}
		char value = ((num >= 0) ? _word[num] : '\0');
		char value2 = ((num2 < _word.Length) ? _word[num2] : '\0');
		switch (c2)
		{
		case 'y':
			if (_index != _word.Length - 1 || "aeiouáéíóúü".IndexOf(value) < 0)
			{
				return '\0';
			}
			return 'j';
		default:
			return '\0';
		case 'i':
		case 'u':
		case 'ü':
			if ("aeoáéó".IndexOf(value) >= 0 || "aeoáéó".IndexOf(value2) >= 0)
			{
				if (c2 != 'i')
				{
					return 'w';
				}
				return 'j';
			}
			if (c2 == 'i' && "uúü".IndexOf(value2) >= 0)
			{
				return 'j';
			}
			if ((c2 == 'u' || c2 == 'ü') && "ií".IndexOf(value2) >= 0)
			{
				return 'w';
			}
			return '\0';
		}
	}

	private static bool RuleMatches(PhonemeRule _rule, string _word, int _index, LanguageRuleSet _language)
	{
		if (_index + _rule.letters.Length > _word.Length)
		{
			return false;
		}
		for (int i = 0; i < _rule.letters.Length; i++)
		{
			if (_word[_index + i] != _rule.letters[i])
			{
				return false;
			}
		}
		if (!ContextMatches(_rule.contextBefore, _word, _index - 1, _language))
		{
			return false;
		}
		if (!ContextMatches(_rule.contextAfter, _word, _index + _rule.letters.Length, _language))
		{
			return false;
		}
		return true;
	}

	private static bool ContextMatches(char _context, string _word, int _index, LanguageRuleSet _language)
	{
		if (_context == ' ')
		{
			return true;
		}
		bool flag = _index < 0 || _index >= _word.Length;
		switch (_context)
		{
		case '#':
			return flag;
		case 'N':
			if (!flag)
			{
				return _language.vowels.IndexOf(_word[_index]) < 0;
			}
			return true;
		default:
		{
			if (flag)
			{
				return false;
			}
			char c2 = _word[_index];
			bool flag2 = _language.vowels.IndexOf(c2) >= 0;
			switch (_context)
			{
			case 'V':
				return flag2;
			case 'C':
				return !flag2;
			case 'F':
				return _language.frontVowels.IndexOf(c2) >= 0;
			case 'G':
				if (flag2)
				{
					return false;
				}
				if (_index + 1 >= _word.Length)
				{
					return false;
				}
				return _language.vowels.IndexOf(_word[_index + 1]) < 0;
			default:
				return c2 == _context;
			}
		}
		}
	}

	private static void BuildLanguages()
	{
		Dictionary<string, LanguageRuleSet> dictionary = new Dictionary<string, LanguageRuleSet>(StringComparer.OrdinalIgnoreCase)
		{
			{
				"sv",
				BuildSwedish()
			},
			{
				"da",
				BuildDanish()
			},
			{
				"fi",
				BuildFinnish()
			},
			{
				"pt-PT",
				BuildPortuguese(_brazilian: false)
			},
			{
				"pt-BR",
				BuildPortuguese(_brazilian: true)
			},
			{
				"fr",
				BuildFrench()
			},
			{
				"it",
				BuildItalian()
			},
			{
				"de",
				BuildGerman()
			},
			{
				"es-ES",
				BuildSpanish(_spain: true)
			},
			{
				"es",
				BuildSpanish(_spain: false)
			},
			{
				"ru",
				BuildRussian()
			},
			{
				"uk",
				BuildUkrainian()
			},
			{
				"tr",
				BuildTurkish()
			},
			{
				"pl",
				BuildPolish()
			},
			{
				"ja",
				BuildJapaneseNumbers()
			},
			{
				"ko",
				BuildKoreanNumbers()
			},
			{
				"zh",
				BuildChineseNumbers()
			},
			{
				"th",
				BuildThaiNumbers()
			},
			{
				"ar",
				BuildArabicNumbers()
			}
		};
		dictionary.Add("pt", dictionary["pt-BR"]);
		languages = dictionary;
	}

	public static List<string> SplitSpokenWords(string _word)
	{
		List<string> list = new List<string>();
		if (string.IsNullOrEmpty(_word))
		{
			return list;
		}
		StringBuilder stringBuilder = new StringBuilder();
		char previousClass = ' ';
		char previousChar = ' ';
		foreach (string item in SpokenTextElements(_word))
		{
			if (!char.IsWhiteSpace(item, 0))
			{
				switch (item)
				{
				case "-":
				case "‐":
				case "‑":
					break;
				default:
				{
					string text = NormalizeSpokenText(item);
					char c2 = ((text.Length > 0) ? text[0] : ' ');
					char c3 = ((HanCharacterLength(text, 0) > 0) ? 'K' : SpokenWordCharClass(c2));
					bool flag = SpokenWordSplit(previousClass, c3, previousChar, c2);
					if ((stringBuilder.Length > 0) & flag)
					{
						list.Add(stringBuilder.ToString());
						stringBuilder.Clear();
					}
					stringBuilder.Append(item);
					if (c3 != 'P')
					{
						previousClass = c3;
						previousChar = c2;
					}
					continue;
				}
				}
			}
			if (stringBuilder.Length > 0)
			{
				list.Add(stringBuilder.ToString());
			}
			stringBuilder.Clear();
			previousClass = ' ';
			previousChar = ' ';
		}
		if (stringBuilder.Length > 0)
		{
			list.Add(stringBuilder.ToString());
		}
		return list;
	}

	private static bool SpokenWordSplit(char _previousClass, char _charClass, char _previousChar, char _char)
	{
		if (_previousClass == ' ' || _charClass == 'P')
		{
			return false;
		}
		if ("HKT".IndexOf(_previousClass) >= 0)
		{
			return "HKT".IndexOf(_charClass) < 0;
		}
		if (_previousClass != _charClass)
		{
			return true;
		}
		return false;
	}

	private static char SpokenWordCharClass(char _char)
	{
		if (_char >= '一' && _char <= '鿿')
		{
			return 'K';
		}
		if (_char >= '㐀' && _char <= '䶿')
		{
			return 'K';
		}
		if (_char >= '豈' && _char <= '\ufaff')
		{
			return 'K';
		}
		switch (_char)
		{
		case '々':
			return 'K';
		default:
			if (_char != 'ゝ' && _char != 'ゞ')
			{
				if (_char >= 'ァ' && _char <= 'ヺ' && _char != '・')
				{
					return 'T';
				}
				if (_char == 'ー' || _char == 'ヽ' || _char == 'ヾ')
				{
					return 'T';
				}
				if ((_char >= '가' && _char <= '힣') || (_char >= 'ᄀ' && _char <= 'ᇿ'))
				{
					return 'G';
				}
				if (char.IsDigit(_char))
				{
					return 'D';
				}
				if (_char >= 'ก' && _char <= '๛')
				{
					return 'S';
				}
				if (_char >= 'ء' && _char <= 'ۿ')
				{
					return 'A';
				}
				if (_char >= 'Ѐ' && _char <= 'ԯ')
				{
					return 'R';
				}
				if (char.IsLetter(_char))
				{
					return 'L';
				}
				return 'P';
			}
			goto case 'ぁ';
		case 'ぁ':
		case 'あ':
		case 'ぃ':
		case 'い':
		case 'ぅ':
		case 'う':
		case 'ぇ':
		case 'え':
		case 'ぉ':
		case 'お':
		case 'か':
		case 'が':
		case 'き':
		case 'ぎ':
		case 'く':
		case 'ぐ':
		case 'け':
		case 'げ':
		case 'こ':
		case 'ご':
		case 'さ':
		case 'ざ':
		case 'し':
		case 'じ':
		case 'す':
		case 'ず':
		case 'せ':
		case 'ぜ':
		case 'そ':
		case 'ぞ':
		case 'た':
		case 'だ':
		case 'ち':
		case 'ぢ':
		case 'っ':
		case 'つ':
		case 'づ':
		case 'て':
		case 'で':
		case 'と':
		case 'ど':
		case 'な':
		case 'に':
		case 'ぬ':
		case 'ね':
		case 'の':
		case 'は':
		case 'ば':
		case 'ぱ':
		case 'ひ':
		case 'び':
		case 'ぴ':
		case 'ふ':
		case 'ぶ':
		case 'ぷ':
		case 'へ':
		case 'べ':
		case 'ぺ':
		case 'ほ':
		case 'ぼ':
		case 'ぽ':
		case 'ま':
		case 'み':
		case 'む':
		case 'め':
		case 'も':
		case 'ゃ':
		case 'や':
		case 'ゅ':
		case 'ゆ':
		case 'ょ':
		case 'よ':
		case 'ら':
		case 'り':
		case 'る':
		case 'れ':
		case 'ろ':
		case 'ゎ':
		case 'わ':
		case 'ゐ':
		case 'ゑ':
		case 'を':
		case 'ん':
		case 'ゔ':
		case 'ゕ':
		case 'ゖ':
			return 'H';
		}
	}

	public static string ResolveLocale(ref string _text, string _localeCode)
	{
		string text = ParseForcedLocale(ref _text);
		if (text != null)
		{
			return text;
		}
		if (!LocaleSupported(_localeCode))
		{
			return "en-US";
		}
		return _localeCode;
	}

	private static string ParseForcedLocale(ref string _text)
	{
		if (string.IsNullOrEmpty(_text))
		{
			return null;
		}
		if (languages == null)
		{
			BuildLanguages();
		}
		string text = _text.TrimStart();
		if (!text.StartsWith("["))
		{
			return null;
		}
		int num = text.IndexOf(']');
		if (num < 3 || num > 12)
		{
			return null;
		}
		string text2 = NormalizeLocaleTag(text.Substring(1, num - 1));
		if (text2 == null)
		{
			return null;
		}
		_text = text.Substring(num + 1).TrimStart();
		return text2;
	}

	private static string NormalizeLocaleTag(string _tag)
	{
		foreach (char c2 in _tag)
		{
			if (!char.IsLetterOrDigit(c2) && c2 != '-')
			{
				return null;
			}
		}
		int num = _tag.IndexOf('-');
		string text = _tag.ToLowerInvariant();
		if (num >= 0)
		{
			text = text.Substring(0, num) + "-" + _tag.Substring(num + 1).ToUpperInvariant();
		}
		string text2 = ((num < 0) ? text : text.Substring(0, num));
		if (!LocaleSupported(text))
		{
			return null;
		}
		if (text2 == "en")
		{
			return "en-US";
		}
		return text;
	}

	public static string DetectLocale(string _text, string _fallbackLocaleCode)
	{
		if (string.IsNullOrEmpty(_text))
		{
			return _fallbackLocaleCode;
		}
		if (detectionWords == null)
		{
			BuildDetection();
		}
		Dictionary<string, int> scores = new Dictionary<string, int>();
		string lowerText = _text.ToLowerInvariant();
		DetectionScoreLetters(scores, lowerText);
		DetectionScoreWords(scores, lowerText);
		return DetectionDecide(scores, _fallbackLocaleCode);
	}

	private static void DetectionScoreLetters(Dictionary<string, int> _scores, string _lowerText)
	{
		foreach (char key in _lowerText)
		{
			if (detectionStrongLetters.TryGetValue(key, out var value))
			{
				AddDetectionScore(_scores, value, 4);
			}
			if (detectionWeakLetters.TryGetValue(key, out var value2))
			{
				string[] array = value2;
				foreach (string languageKey in array)
				{
					AddDetectionScore(_scores, languageKey, 1);
				}
			}
		}
	}

	private static void DetectionScoreWords(Dictionary<string, int> _scores, string _lowerText)
	{
		string[] array = _lowerText.Split(' ');
		for (int i = 0; i < array.Length; i++)
		{
			string text = CleanWord(array[i]);
			if (text.Length == 0)
			{
				continue;
			}
			foreach (KeyValuePair<string, HashSet<string>> detectionWord in detectionWords)
			{
				if (detectionWord.Value.Contains(text))
				{
					AddDetectionScore(_scores, detectionWord.Key, 2);
				}
			}
		}
	}

	private static string DetectionDecide(Dictionary<string, int> _scores, string _fallbackLocaleCode)
	{
		string text = DetectionKey(_fallbackLocaleCode);
		int value = 0;
		_scores.TryGetValue(text, out value);
		string text2 = null;
		int num = 0;
		foreach (KeyValuePair<string, int> _score in _scores)
		{
			if (_score.Value > num)
			{
				num = _score.Value;
				text2 = _score.Key;
			}
		}
		if (text2 == null || text2 == text)
		{
			return _fallbackLocaleCode;
		}
		if (num < 4 || num <= value + 1)
		{
			return _fallbackLocaleCode;
		}
		return DetectionLocale(text2, _fallbackLocaleCode);
	}

	private static void AddDetectionScore(Dictionary<string, int> _scores, string _languageKey, int _score)
	{
		_scores.TryGetValue(_languageKey, out var value);
		_scores[_languageKey] = value + _score;
	}

	private static string DetectionKey(string _localeCode)
	{
		if (string.IsNullOrEmpty(_localeCode))
		{
			return "en";
		}
		int num = _localeCode.IndexOf('-');
		if (num >= 0)
		{
			return _localeCode.Substring(0, num);
		}
		return _localeCode;
	}

	private static string DetectionLocale(string _languageKey, string _fallbackLocaleCode)
	{
		switch (_languageKey)
		{
		case "en":
			return "en-US";
		case "pt":
			if (!(_fallbackLocaleCode == "pt-PT"))
			{
				return "pt-BR";
			}
			return "pt-PT";
		case "es":
			if (!(_fallbackLocaleCode == "es-ES"))
			{
				return "es";
			}
			return "es-ES";
		default:
			return _languageKey;
		}
	}

	private static void BuildDetection()
	{
		detectionStrongLetters = new Dictionary<char, string>
		{
			{ 'ß', "de" },
			{ 'ñ', "es" },
			{ '¿', "es" },
			{ '¡', "es" },
			{ 'ã', "pt" },
			{ 'õ', "pt" },
			{ 'æ', "da" },
			{ 'ø', "da" },
			{ 'ı', "tr" },
			{ 'ğ', "tr" },
			{ 'ş', "tr" },
			{ 'ł', "pl" },
			{ 'ą', "pl" },
			{ 'ę', "pl" },
			{ 'ś', "pl" },
			{ 'ź', "pl" },
			{ 'ż', "pl" },
			{ 'œ', "fr" }
		};
		Dictionary<char, string[]> dictionary = new Dictionary<char, string[]>();
		dictionary.Add('ä', new string[3] { "sv", "fi", "de" });
		dictionary.Add('ö', new string[4] { "sv", "fi", "de", "tr" });
		dictionary.Add('å', new string[2] { "sv", "da" });
		dictionary.Add('ü', new string[2] { "de", "tr" });
		dictionary.Add('é', new string[4] { "fr", "es", "pt", "it" });
		dictionary.Add('è', new string[2] { "fr", "it" });
		dictionary.Add('ê', new string[2] { "fr", "pt" });
		dictionary.Add('à', new string[3] { "fr", "it", "pt" });
		dictionary.Add('ç', new string[3] { "fr", "pt", "tr" });
		dictionary.Add('í', new string[2] { "es", "pt" });
		dictionary.Add('ó', new string[3] { "es", "pt", "pl" });
		dictionary.Add('ú', new string[2] { "es", "pt" });
		dictionary.Add('ì', new string[1] { "it" });
		dictionary.Add('ò', new string[1] { "it" });
		dictionary.Add('ù', new string[2] { "fr", "it" });
		dictionary.Add('ć', new string[1] { "pl" });
		dictionary.Add('ń', new string[1] { "pl" });
		detectionWeakLetters = dictionary;
		detectionWords = new Dictionary<string, HashSet<string>>
		{
			{
				"en",
				new HashSet<string>
				{
					"the", "is", "are", "and", "you", "this", "that", "what", "where", "here",
					"there", "come", "run", "help", "have", "not", "with", "was", "but", "its",
					"im", "dont", "on", "no", "we", "they", "will", "go", "get", "good",
					"yes", "i", "die", "dead"
				}
			},
			{
				"sv",
				new HashSet<string>
				{
					"och", "jag", "är", "det", "att", "inte", "har", "kan", "ska", "vill",
					"från", "här", "där", "vad", "vem", "hur", "kom", "spring", "hjälp", "vi",
					"ni", "den", "med", "för", "på", "du", "en", "ett", "till", "min",
					"din", "nu", "bra", "hej", "ja"
				}
			},
			{
				"da",
				new HashSet<string>
				{
					"og", "jeg", "er", "det", "at", "ikke", "har", "kan", "skal", "vil",
					"fra", "her", "hvor", "hvad", "hvem", "hvordan", "kom", "løb", "hjælp", "vi",
					"den", "med", "til", "på", "du", "en", "et", "min", "din", "nu",
					"godt", "hej", "ja"
				}
			},
			{
				"fi",
				new HashSet<string>
				{
					"ja", "minä", "mä", "sä", "on", "ei", "se", "että", "mitä", "missä",
					"kuka", "miten", "tule", "juokse", "apua", "olen", "olet", "mutta", "tämä", "täällä",
					"nyt", "hyvä", "joo", "mun", "sun", "me", "te", "hei"
				}
			},
			{
				"pt",
				new HashSet<string>
				{
					"e", "o", "que", "não", "nao", "sim", "você", "voce", "para", "com",
					"está", "esta", "aqui", "ali", "onde", "quem", "como", "corre", "corram", "ajuda",
					"socorro", "vamos", "eu", "meu", "minha", "isso", "muito", "mas", "tem", "bom",
					"olá", "ola", "obrigado", "obrigada"
				}
			},
			{
				"es",
				new HashSet<string>
				{
					"y", "el", "la", "los", "las", "es", "no", "sí", "que", "para",
					"con", "está", "esta", "aquí", "aqui", "ahí", "dónde", "donde", "quién", "quien",
					"cómo", "como", "corre", "corran", "ayuda", "socorro", "vamos", "yo", "mi", "esto",
					"eso", "muy", "pero", "hay", "bueno", "hola", "gracias"
				}
			},
			{
				"fr",
				new HashSet<string>
				{
					"le", "la", "les", "et", "est", "je", "tu", "il", "elle", "ne",
					"pas", "que", "qui", "pour", "avec", "ici", "là", "où", "cours", "courez",
					"aide", "nous", "vous", "mon", "ma", "cest", "jai", "suis", "très", "tres",
					"oui", "non", "bonjour", "merci", "vite"
				}
			},
			{
				"it",
				new HashSet<string>
				{
					"il", "lo", "la", "le", "gli", "e", "è", "che", "chi", "non",
					"per", "con", "qui", "qua", "dove", "come", "corri", "correte", "aiuto", "noi",
					"voi", "mio", "mia", "ma", "sono", "sei", "molto", "ciao", "grazie", "andiamo",
					"presto"
				}
			},
			{
				"de",
				new HashSet<string>
				{
					"der", "die", "das", "und", "ist", "ich", "du", "er", "sie", "es",
					"nicht", "kein", "was", "wer", "wo", "wie", "hier", "da", "komm", "lauf",
					"lauft", "hilfe", "wir", "ihr", "mein", "aber", "mit", "für", "auf", "ja",
					"nein", "gut", "hallo", "danke", "schnell"
				}
			},
			{
				"tr",
				new HashSet<string>
				{
					"ve", "bir", "bu", "şu", "ne", "evet", "hayır", "hayir", "koş", "kos",
					"kaç", "kac", "yardım", "yardim", "burada", "nerede", "nasıl", "nasil", "geliyor", "var",
					"yok", "ben", "sen", "biz", "siz", "ama", "çok", "cok", "iyi", "merhaba"
				}
			},
			{
				"pl",
				new HashSet<string>
				{
					"i", "w", "z", "na", "to", "jest", "są", "nie", "tak", "co",
					"kto", "gdzie", "jak", "tu", "tutaj", "tam", "biegnij", "uciekaj", "pomoc", "pomocy",
					"my", "wy", "mój", "moj", "ale", "bardzo", "się", "sie", "dobra", "cześć",
					"czesc", "dzięki", "dzieki", "szybko"
				}
			}
		};
	}

	internal static List<string> GetNumberWords(int value, string localeCode)
	{
		if (languages == null)
		{
			BuildLanguages();
		}
		LanguageRuleSet languageRuleSet = FindLanguage("", localeCode);
		if (value >= 0 && languageRuleSet != null && languageRuleSet.numberWords != null)
		{
			return languageRuleSet.numberWords(value);
		}
		return null;
	}

	internal static string NumberWordsForSpeech(int value, string localeCode)
	{
		List<string> numberWords = GetNumberWords(value, localeCode);
		if (numberWords != null)
		{
			return string.Concat(numberWords);
		}
		return value.ToString(CultureInfo.InvariantCulture);
	}

	internal static bool TryGetNumberWordPhonemes(string word, string localeCode, out string phonemes)
	{
		if (languages == null)
		{
			BuildLanguages();
		}
		LanguageRuleSet languageRuleSet = FindLanguage("", localeCode);
		phonemes = ((languageRuleSet == null) ? null : WordPhonemes(word, languageRuleSet)?.Replace(",", ""));
		return !string.IsNullOrEmpty(phonemes);
	}

	private static bool TryGetNumberPhonemes(string _digits, LanguageRuleSet _language, out string _phonemes)
	{
		_phonemes = null;
		if (_language.numberWords == null)
		{
			return false;
		}
		List<string> list = new List<string>();
		if (!int.TryParse(_digits, NumberStyles.None, CultureInfo.InvariantCulture, out var result) || (_digits.Length > 1 && _digits[0] == '0'))
		{
			foreach (char c2 in _digits)
			{
				list.AddRange(_language.numberWords(c2 - 48));
			}
		}
		else
		{
			list = _language.numberWords(result);
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (string item in list)
		{
			string value = WordPhonemes(item, _language);
			if (string.IsNullOrEmpty(value))
			{
				return false;
			}
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(value);
		}
		if (stringBuilder.Length == 0)
		{
			return false;
		}
		_phonemes = stringBuilder.ToString();
		return true;
	}

	private static List<string> NumberWordsSwedish(int _value)
	{
		string[] array = new string[20]
		{
			"noll", "ett", "två", "tre", "fyra", "fem", "sex", "sju", "åtta", "nio",
			"tio", "elva", "tolv", "tretton", "fjorton", "femton", "sexton", "sjutton", "arton", "nitton"
		};
		string[] array2 = new string[8] { "tjugo", "trettio", "fyrtio", "femtio", "sextio", "sjuttio", "åttio", "nittio" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			list.AddRange((num2 == 1) ? new List<string> { "en" } : NumberWordsSwedish(num2));
			if (list[list.Count - 1] == "ett")
			{
				list[list.Count - 1] = "en";
			}
			list.Add((num != 1000000000) ? ((num2 == 1) ? "miljon" : "miljoner") : ((num2 == 1) ? "miljard" : "miljarder"));
			_value %= num;
			if (_value > 0)
			{
				list.AddRange(NumberWordsSwedish(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			if (_value / 1000 > 1)
			{
				list.AddRange(NumberWordsSwedish(_value / 1000));
				if (list[list.Count - 1] == "ett")
				{
					list[list.Count - 1] = "en";
				}
			}
			else
			{
				list.Add("ett");
			}
			list.Add("tusen");
			_value %= 1000;
		}
		if (_value >= 100)
		{
			if (_value / 100 > 1)
			{
				list.Add(array[_value / 100]);
			}
			list.Add("hundra");
			_value %= 100;
		}
		if (_value >= 20)
		{
			list.Add(array2[_value / 10 - 2]);
			_value %= 10;
		}
		if (_value > 0 || list.Count == 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static List<string> NumberWordsDanish(int _value)
	{
		string[] array = new string[20]
		{
			"nul", "en", "to", "tre", "fire", "fem", "seks", "syv", "otte", "ni",
			"ti", "elleve", "tolv", "tretten", "fjorten", "femten", "seksten", "sytten", "atten", "nitten"
		};
		string[] array2 = new string[8] { "tyve", "tredive", "fyrre", "halvtreds", "tres", "halvfjerds", "firs", "halvfems" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			list.AddRange((num2 == 1) ? new List<string> { "en" } : NumberWordsDanish(num2));
			list.Add((num != 1000000000) ? ((num2 == 1) ? "million" : "millioner") : ((num2 == 1) ? "milliard" : "milliarder"));
			_value %= num;
			if (_value > 0 && _value < 100)
			{
				list.Add("og");
			}
			if (_value > 0)
			{
				list.AddRange(NumberWordsDanish(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			if (_value / 1000 > 1)
			{
				list.AddRange(NumberWordsDanish(_value / 1000));
			}
			else
			{
				list.Add("et");
			}
			list.Add("tusind");
			_value %= 1000;
			if (_value > 0 && _value < 100)
			{
				list.Add("og");
			}
		}
		if (_value >= 100)
		{
			if (_value / 100 > 1)
			{
				list.Add(array[_value / 100]);
			}
			else
			{
				list.Add("et");
			}
			list.Add("hundrede");
			_value %= 100;
			if (_value > 0)
			{
				list.Add("og");
			}
		}
		if (_value >= 20)
		{
			if (_value % 10 > 0)
			{
				list.Add(array[_value % 10]);
				list.Add("og");
			}
			list.Add(array2[_value / 10 - 2]);
			_value = 0;
		}
		else if (_value > 0 || list.Count == 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static List<string> NumberWordsFinnish(int _value)
	{
		return new List<string> { NumberCompoundFinnish(_value) };
	}

	private static string NumberCompoundFinnish(int _value)
	{
		string[] array = new string[10] { "nolla", "yksi", "kaksi", "kolme", "neljä", "viisi", "kuusi", "seitsemän", "kahdeksan", "yhdeksän" };
		if (_value == 0)
		{
			return array[0];
		}
		StringBuilder stringBuilder = new StringBuilder();
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			stringBuilder.Append(NumberCompoundFinnish(num2));
			stringBuilder.Append((num != 1000000000) ? ((num2 == 1) ? "miljoona" : "miljoonaa") : ((num2 == 1) ? "miljardi" : "miljardia"));
			_value %= num;
			if (_value > 0)
			{
				stringBuilder.Append(NumberCompoundFinnish(_value));
			}
			return stringBuilder.ToString();
		}
		if (_value >= 1000)
		{
			if (_value / 1000 > 1)
			{
				stringBuilder.Append(NumberCompoundFinnish(_value / 1000));
				stringBuilder.Append("tuhatta");
			}
			else
			{
				stringBuilder.Append("tuhat");
			}
			_value %= 1000;
		}
		if (_value >= 100)
		{
			if (_value / 100 > 1)
			{
				stringBuilder.Append(array[_value / 100]);
				stringBuilder.Append("sataa");
			}
			else
			{
				stringBuilder.Append("sata");
			}
			_value %= 100;
		}
		if (_value >= 20)
		{
			stringBuilder.Append(array[_value / 10]);
			stringBuilder.Append("kymmentä");
			_value %= 10;
		}
		else if (_value >= 11)
		{
			stringBuilder.Append(array[_value - 10]);
			stringBuilder.Append("toista");
			_value = 0;
		}
		else if (_value == 10)
		{
			stringBuilder.Append("kymmenen");
			_value = 0;
		}
		if (_value > 0)
		{
			stringBuilder.Append(array[_value]);
		}
		return stringBuilder.ToString();
	}

	private static List<string> NumberWordsPortuguese(int _value, bool _brazilian)
	{
		string[] array = new string[20]
		{
			"zero",
			"um",
			"dois",
			"três",
			"quatro",
			"cinco",
			"seis",
			"sete",
			"oito",
			"nove",
			"dez",
			"onze",
			"doze",
			"treze",
			"catorze",
			"quinze",
			_brazilian ? "dezesseis" : "dezasseis",
			_brazilian ? "dezessete" : "dezassete",
			"dezoito",
			_brazilian ? "dezenove" : "dezanove"
		};
		string[] array2 = new string[8] { "vinte", "trinta", "quarenta", "cinquenta", "sessenta", "setenta", "oitenta", "noventa" };
		string[] array3 = new string[9] { "cento", "duzentos", "trezentos", "quatrocentos", "quinhentos", "seiscentos", "setecentos", "oitocentos", "novecentos" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = ((_brazilian && _value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			list.AddRange(NumberWordsPortuguese(num2, _brazilian));
			list.Add((num != 1000000000) ? ((num2 == 1) ? "milhão" : "milhões") : ((num2 == 1) ? "bilhão" : "bilhões"));
			_value %= num;
			if (_value > 0 && (_value < 100 || (_value < 1000 && _value % 100 == 0)))
			{
				list.Add("e");
			}
			if (_value > 0)
			{
				list.AddRange(NumberWordsPortuguese(_value, _brazilian));
			}
			return list;
		}
		if (_value >= 1000)
		{
			if (_value / 1000 > 1)
			{
				list.AddRange(NumberWordsPortuguese(_value / 1000, _brazilian));
			}
			list.Add("mil");
			_value %= 1000;
			if (_value > 0 && (_value < 100 || _value % 100 == 0))
			{
				list.Add("e");
			}
		}
		if (_value >= 100)
		{
			if (_value == 100)
			{
				list.Add("cem");
				_value = 0;
			}
			else
			{
				list.Add(array3[_value / 100 - 1]);
				_value %= 100;
				if (_value > 0)
				{
					list.Add("e");
				}
			}
		}
		if (_value >= 20)
		{
			list.Add(array2[_value / 10 - 2]);
			_value %= 10;
			if (_value > 0)
			{
				list.Add("e");
			}
		}
		if (_value > 0 || list.Count == 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static LanguageRuleSet BuildSwedish()
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.vowels = "aeiouyåäö";
		languageRuleSet.frontVowels = "eiyäö";
		languageRuleSet.numberWords = NumberWordsSwedish;
		languageRuleSet.wordExceptions = new Dictionary<string, string>
		{
			{ "le", "le" },
			{ "ser", "ser" },
			{ "ner", "ner" },
			{ "hjälp", "j,elp" },
			{ "hjälpa", "j,elp,A" },
			{ "hjälper", "j,elp,@,r" },
			{ "inte", "I,n,t,@" },
			{ "till", "t,I,l" },
			{ "vill", "v,I,l" },
			{ "ville", "v,I,l,@" },
			{ "gick", "j,I,k" },
			{ "gjorde", "j,U,d,e" },
			{ "gör", "j,3,r" },
			{ "dörr", "d,3,r" },
			{ "dörren", "d,3,r,@,n" },
			{ "farligt", "f,A,r,l,I,t" },
			{ "försiktigt", "f,3,S,I,k,t,I,t" },
			{ "batteri", "b,A,t,@,r,i" },
			{ "batteriet", "b,A,t,@,r,i,@,t" },
			{ "och", "0,k" },
			{ "det", "d,e" },
			{ "de", "d,0,m" },
			{ "dem", "d,0,m" },
			{ "jag", "j,A" },
			{ "vad", "v,A" },
			{ "med", "m,e" },
			{ "mig", "m,eI" },
			{ "dig", "d,eI" },
			{ "sig", "s,eI" },
			{ "är", "ee" },
			{ "va", "v,A" },
			{ "som", "s,0,m" },
			{ "om", "0,m" },
			{ "kom", "k,0,m" },
			{ "men", "m,e,n" },
			{ "den", "d,e,n" },
			{ "min", "m,I,n" },
			{ "din", "d,I,n" },
			{ "sin", "s,I,n" },
			{ "han", "h,&,n" },
			{ "hon", "h,0,n" },
			{ "kan", "k,&,n" },
			{ "man", "m,&,n" },
			{ "genom", "j,e,n,0,m" },
			{ "säga", "s,e,j,A" },
			{ "krig", "k,r,i,g" }
		};
		languageRuleSet.rules = new PhonemeRule[73]
		{
			new PhonemeRule("stj", "S"),
			new PhonemeRule("skj", "S"),
			new PhonemeRule("sch", "S"),
			new PhonemeRule("sj", "S"),
			new PhonemeRule("tion", "S,u,n"),
			new PhonemeRule("sion", "S,u,n"),
			new PhonemeRule("tj", "S"),
			new PhonemeRule("kj", "S"),
			new PhonemeRule("sk", "S", ' ', 'F'),
			new PhonemeRule("ck", "k"),
			new PhonemeRule("ch", "S"),
			new PhonemeRule("dj", "j", '#'),
			new PhonemeRule("hj", "j", '#'),
			new PhonemeRule("lj", "j", '#'),
			new PhonemeRule("gj", "j", '#'),
			new PhonemeRule("rs", "S"),
			new PhonemeRule("gn", "N,n", 'V'),
			new PhonemeRule("ng", "N"),
			new PhonemeRule("rg", "r,j", ' ', '#'),
			new PhonemeRule("lg", "l,j", ' ', '#'),
			new PhonemeRule("g", "j", '#', 'F'),
			new PhonemeRule("k", "S", '#', 'F'),
			new PhonemeRule("qu", "k,v"),
			new PhonemeRule("q", "k"),
			new PhonemeRule("ej", "eI"),
			new PhonemeRule("aj", "aI"),
			new PhonemeRule("oj", "oI"),
			new PhonemeRule("åj", "oI"),
			new PhonemeRule("er", "@,r", 'C', '#'),
			new PhonemeRule("en", "@,n", 'C', '#'),
			new PhonemeRule("et", "@,t", 'C', '#'),
			new PhonemeRule("on", "0,n", 'C', '#'),
			new PhonemeRule("igt", "I,t", 'C', '#'),
			new PhonemeRule("ig", "I", 'C', '#'),
			new PhonemeRule("a", "&", ' ', 'G'),
			new PhonemeRule("a", "A"),
			new PhonemeRule("e", "@", 'C', '#'),
			new PhonemeRule("e", "e", ' ', 'G'),
			new PhonemeRule("e", "ee"),
			new PhonemeRule("i", "I", ' ', 'G'),
			new PhonemeRule("i", "i"),
			new PhonemeRule("o", "0", ' ', 'G'),
			new PhonemeRule("o", "u"),
			new PhonemeRule("u", "U", ' ', 'G'),
			new PhonemeRule("u", "u"),
			new PhonemeRule("y", "I", ' ', 'G'),
			new PhonemeRule("y", "i"),
			new PhonemeRule("å", "0", ' ', 'G'),
			new PhonemeRule("å", "O"),
			new PhonemeRule("ä", "&", ' ', 'r'),
			new PhonemeRule("ä", "e", ' ', 'G'),
			new PhonemeRule("ä", "ee"),
			new PhonemeRule("ö", "3"),
			new PhonemeRule("c", "s", ' ', 'F'),
			new PhonemeRule("c", "k"),
			new PhonemeRule("z", "s"),
			new PhonemeRule("x", "k,s"),
			new PhonemeRule("w", "v"),
			new PhonemeRule("b", "b"),
			new PhonemeRule("d", "d"),
			new PhonemeRule("f", "f"),
			new PhonemeRule("g", "g"),
			new PhonemeRule("h", "h"),
			new PhonemeRule("j", "j"),
			new PhonemeRule("k", "k"),
			new PhonemeRule("l", "l"),
			new PhonemeRule("m", "m"),
			new PhonemeRule("n", "n"),
			new PhonemeRule("p", "p"),
			new PhonemeRule("r", "r"),
			new PhonemeRule("s", "s"),
			new PhonemeRule("t", "t"),
			new PhonemeRule("v", "v")
		};
		return languageRuleSet;
	}

	private static LanguageRuleSet BuildDanish()
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.vowels = "aeiouyæøå";
		languageRuleSet.frontVowels = "eiyæø";
		languageRuleSet.numberWords = NumberWordsDanish;
		languageRuleSet.wordExceptions = new Dictionary<string, string>
		{
			{ "sige", "'si" },
			{ "gerne", "'g&rn@" },
			{ "ser", "se@r" },
			{ "hjerte", "'j&rt@" },
			{ "hjælp", "j,elp" },
			{ "hjælpe", "j,elp,@" },
			{ "hvad", "v,&,D" },
			{ "hvem", "v,e,m" },
			{ "hvor", "v,o" },
			{ "hvordan", "v,o,d,&,n" },
			{ "godt", "g,0,d" },
			{ "tak", "t,&,k" },
			{ "nej", "n,aI" },
			{ "ja", "j,&" },
			{ "venstre", "v,e,n,s,d,r,@" },
			{ "højre", "h,oI,r,@" },
			{ "forsigtig", "f,0,s,I,g,d,i" },
			{ "bag", "b,A" },
			{ "vognen", "v,0U,n,@,n" },
			{ "jeg", "j,aI" },
			{ "det", "d,e" },
			{ "de", "d,i" },
			{ "her", "h,e@" },
			{ "der", "d,e@" },
			{ "er", "e@" },
			{ "og", "0" },
			{ "at", "&,d" },
			{ "ikke", "e,g,@" },
			{ "med", "m,e,D" },
			{ "mig", "m,aI" },
			{ "dig", "d,aI" },
			{ "sig", "s,aI" },
			{ "meget", "m,A,j,@,D" },
			{ "lidt", "l,i,t" },
			{ "har", "h,A" },
			{ "var", "v,A" },
			{ "et", "e,t" },
			{ "han", "h,&,n" },
			{ "hun", "h,U,n" },
			{ "den", "d,e,n" },
			{ "kan", "k,&,n" },
			{ "man", "m,&,n" },
			{ "som", "s,0,m" },
			{ "om", "0,m" },
			{ "til", "t,I,l" },
			{ "skal", "s,k,&,l" },
			{ "vil", "v,I,l" },
			{ "kom", "k,0,m" },
			{ "hundrede", "h,u,n,@,D,@" }
		};
		languageRuleSet.rules = new PhonemeRule[104]
		{
			new PhonemeRule("hv", "v", '#'),
			new PhonemeRule("hj", "j", '#'),
			new PhonemeRule("ssionerne", "'S,o,n,@,n,@", ' ', '#'),
			new PhonemeRule("ssionen", "'S,o,n,@,n", ' ', '#'),
			new PhonemeRule("ssioner", "'S,o,n,@", ' ', '#'),
			new PhonemeRule("ssion", "'S,o,n", ' ', '#'),
			new PhonemeRule("tionerne", "'S,o,n,@,n,@", ' ', '#'),
			new PhonemeRule("tionen", "'S,o,n,@,n", ' ', '#'),
			new PhonemeRule("tioner", "'S,o,n,@", ' ', '#'),
			new PhonemeRule("tion", "'S,o,n", ' ', '#'),
			new PhonemeRule("sionerne", "'S,o,n,@,n,@", ' ', '#'),
			new PhonemeRule("sionen", "'S,o,n,@,n", ' ', '#'),
			new PhonemeRule("sioner", "'S,o,n,@", ' ', '#'),
			new PhonemeRule("sion", "'S,o,n", ' ', '#'),
			new PhonemeRule("ssion", "S,o,n"),
			new PhonemeRule("sion", "S,o,n"),
			new PhonemeRule("tion", "S,o,n"),
			new PhonemeRule("sj", "S"),
			new PhonemeRule("igt", "i,t", ' ', '#'),
			new PhonemeRule("ig", "i", ' ', '#'),
			new PhonemeRule("et", "@,D", 'C', '#'),
			new PhonemeRule("rer", "@", 'V', '#'),
			new PhonemeRule("ren", "@,n", 'V', '#'),
			new PhonemeRule("ret", "@,D", 'V', '#'),
			new PhonemeRule("re", "@", 'V', '#'),
			new PhonemeRule("er", "@", ' ', '#'),
			new PhonemeRule("en", "@,n", 'C', '#'),
			new PhonemeRule("dt", "t"),
			new PhonemeRule("ndk", "N,k"),
			new PhonemeRule("ndb", "m,b"),
			new PhonemeRule("ndp", "m,p"),
			new PhonemeRule("nk", "N,k"),
			new PhonemeRule("nb", "m,b"),
			new PhonemeRule("np", "m,p"),
			new PhonemeRule("nd", "n"),
			new PhonemeRule("ld", "l"),
			new PhonemeRule("rd", "r"),
			new PhonemeRule("dd", "D", 'V', 'V'),
			new PhonemeRule("bb", "b"),
			new PhonemeRule("ff", "f"),
			new PhonemeRule("gg", "g"),
			new PhonemeRule("kk", "k"),
			new PhonemeRule("ll", "l"),
			new PhonemeRule("mm", "m"),
			new PhonemeRule("nn", "n"),
			new PhonemeRule("pp", "p"),
			new PhonemeRule("rr", "r"),
			new PhonemeRule("ss", "s"),
			new PhonemeRule("tt", "t"),
			new PhonemeRule("d", "D", 'V', 'V'),
			new PhonemeRule("d", "D", 'V', '#'),
			new PhonemeRule("g", "j", 'V', 'V'),
			new PhonemeRule("g", "j", 'V', '#'),
			new PhonemeRule("ej", "aI"),
			new PhonemeRule("aj", "aI"),
			new PhonemeRule("øj", "oI"),
			new PhonemeRule("av", "aU"),
			new PhonemeRule("ov", "0U"),
			new PhonemeRule("ng", "N"),
			new PhonemeRule("r", "@", 'V'),
			new PhonemeRule("aa", "&&", '#', '#'),
			new PhonemeRule("aa", "&&", 'a'),
			new PhonemeRule("aa", "&&", ' ', 'a'),
			new PhonemeRule("aa", "O"),
			new PhonemeRule("a", "A", ' ', 'r'),
			new PhonemeRule("a", "&"),
			new PhonemeRule("e", "@", 'C', '#'),
			new PhonemeRule("e", "e", ' ', 'G'),
			new PhonemeRule("e", "ee"),
			new PhonemeRule("i", "i", ' ', 'G'),
			new PhonemeRule("i", "ii"),
			new PhonemeRule("o", "0", ' ', 'G'),
			new PhonemeRule("o", "o"),
			new PhonemeRule("u", "U", ' ', 'G'),
			new PhonemeRule("u", "u"),
			new PhonemeRule("y", "I", ' ', 'G'),
			new PhonemeRule("y", "II"),
			new PhonemeRule("æ", "e", ' ', 'G'),
			new PhonemeRule("æ", "ee"),
			new PhonemeRule("ø", "3"),
			new PhonemeRule("å", "0", ' ', 'G'),
			new PhonemeRule("å", "O"),
			new PhonemeRule("c", "s", ' ', 'F'),
			new PhonemeRule("c", "k"),
			new PhonemeRule("z", "s"),
			new PhonemeRule("x", "k,s"),
			new PhonemeRule("w", "v"),
			new PhonemeRule("qu", "k,v"),
			new PhonemeRule("q", "k"),
			new PhonemeRule("b", "b"),
			new PhonemeRule("d", "d"),
			new PhonemeRule("f", "f"),
			new PhonemeRule("g", "g"),
			new PhonemeRule("h", "h"),
			new PhonemeRule("j", "j"),
			new PhonemeRule("k", "k"),
			new PhonemeRule("l", "l"),
			new PhonemeRule("m", "m"),
			new PhonemeRule("n", "n"),
			new PhonemeRule("p", "p"),
			new PhonemeRule("r", "r"),
			new PhonemeRule("s", "s"),
			new PhonemeRule("t", "t"),
			new PhonemeRule("v", "v")
		};
		return languageRuleSet;
	}

	private static LanguageRuleSet BuildFinnish()
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.vowels = "aeiouyäöå";
		languageRuleSet.frontVowels = "eiyäö";
		languageRuleSet.numberWords = NumberWordsFinnish;
		languageRuleSet.stress = StressRule.First;
		languageRuleSet.wordExceptions = new Dictionary<string, string>();
		languageRuleSet.rules = new PhonemeRule[49]
		{
			new PhonemeRule("ai", "aI"),
			new PhonemeRule("au", "aU"),
			new PhonemeRule("oi", "oI"),
			new PhonemeRule("ei", "eI"),
			new PhonemeRule("äi", "&I"),
			new PhonemeRule("öi", "3I"),
			new PhonemeRule("ou", "oU"),
			new PhonemeRule("uo", "uo"),
			new PhonemeRule("yö", "I3"),
			new PhonemeRule("ie", "ie"),
			new PhonemeRule("aa", "AA"),
			new PhonemeRule("a", "A"),
			new PhonemeRule("ee", "ee"),
			new PhonemeRule("e", "e"),
			new PhonemeRule("ii", "ii"),
			new PhonemeRule("i", "I"),
			new PhonemeRule("oo", "oo"),
			new PhonemeRule("o", "o"),
			new PhonemeRule("uu", "uu"),
			new PhonemeRule("u", "U"),
			new PhonemeRule("yy", "ii"),
			new PhonemeRule("y", "I"),
			new PhonemeRule("ää", "&&"),
			new PhonemeRule("ä", "&"),
			new PhonemeRule("öö", "33"),
			new PhonemeRule("ö", "3"),
			new PhonemeRule("å", "o"),
			new PhonemeRule("ng", "NN"),
			new PhonemeRule("nk", "N,k"),
			new PhonemeRule("c", "k"),
			new PhonemeRule("q", "k"),
			new PhonemeRule("w", "v"),
			new PhonemeRule("x", "k,s"),
			new PhonemeRule("z", "t,s"),
			new PhonemeRule("b", "b"),
			new PhonemeRule("d", "d"),
			new PhonemeRule("f", "f"),
			new PhonemeRule("g", "g"),
			new PhonemeRule("h", "h"),
			new PhonemeRule("j", "j"),
			new PhonemeRule("k", "k"),
			new PhonemeRule("l", "l"),
			new PhonemeRule("m", "m"),
			new PhonemeRule("n", "n"),
			new PhonemeRule("p", "p"),
			new PhonemeRule("r", "r"),
			new PhonemeRule("s", "s"),
			new PhonemeRule("t", "t"),
			new PhonemeRule("v", "v")
		};
		return languageRuleSet;
	}

	private static LanguageRuleSet BuildPortuguese(bool _brazilian)
	{
		List<PhonemeRule> list = new List<PhonemeRule>
		{
			new PhonemeRule("nh", "n,j"),
			new PhonemeRule("lh", "l,j"),
			new PhonemeRule("ch", "S"),
			new PhonemeRule("sc", "s", ' ', 'F'),
			new PhonemeRule("ss", "s"),
			new PhonemeRule("ç", "s"),
			new PhonemeRule("qu", "k", ' ', 'F'),
			new PhonemeRule("qu", "k,w"),
			new PhonemeRule("q", "k"),
			new PhonemeRule("gu", "g", ' ', 'F'),
			new PhonemeRule("g", "Z", ' ', 'F'),
			new PhonemeRule("c", "s", ' ', 'F'),
			new PhonemeRule("c", "k"),
			new PhonemeRule("x", "z", 'e', 'V'),
			new PhonemeRule("x", "S"),
			new PhonemeRule("h", ""),
			new PhonemeRule("ão", "aUN"),
			new PhonemeRule("ãe", "&IN"),
			new PhonemeRule("õe", "oIN"),
			new PhonemeRule("ã", "VN"),
			new PhonemeRule("õ", "oN"),
			new PhonemeRule("am", "aUN", ' ', '#'),
			new PhonemeRule("im", "i,N", ' ', '#'),
			new PhonemeRule("om", "o,N", ' ', '#'),
			new PhonemeRule("um", "u,N", ' ', '#')
		};
		if (_brazilian)
		{
			list.Add(new PhonemeRule("rr", "h"));
			list.Add(new PhonemeRule("r", "h", '#'));
			list.Add(new PhonemeRule("ém", "'eIN", ' ', '#'));
			list.Add(new PhonemeRule("éns", "'eIN,s", ' ', '#'));
			list.Add(new PhonemeRule("êm", "'eIN", ' ', '#'));
			list.Add(new PhonemeRule("êns", "'eIN,s", ' ', '#'));
			list.Add(new PhonemeRule("em", "eIN", ' ', '#'));
			list.Add(new PhonemeRule("ens", "eIN,s", ' ', '#'));
			list.Add(new PhonemeRule("tes", "tS,I,s", ' ', '#'));
			list.Add(new PhonemeRule("des", "dZ,I,s", ' ', '#'));
			list.Add(new PhonemeRule("te", "tS,I", ' ', '#'));
			list.Add(new PhonemeRule("de", "dZ,I", ' ', '#'));
			list.Add(new PhonemeRule("ti", "tS,i"));
			list.Add(new PhonemeRule("di", "dZ,i"));
			list.Add(new PhonemeRule("os", "U,s", ' ', '#'));
			list.Add(new PhonemeRule("as", "V,s", ' ', '#'));
			list.Add(new PhonemeRule("es", "I,s", ' ', '#'));
			list.Add(new PhonemeRule("e", "I", ' ', '#'));
			list.Add(new PhonemeRule("l", "U", ' ', 'C'));
			list.Add(new PhonemeRule("l", "U", ' ', '#'));
			list.Add(new PhonemeRule("s", "s", ' ', '#'));
			list.Add(new PhonemeRule("z", "s", ' ', '#'));
		}
		else
		{
			list.Add(new PhonemeRule("rr", "r"));
			list.Add(new PhonemeRule("ém", "'&IN", ' ', '#'));
			list.Add(new PhonemeRule("éns", "'&IN,S", ' ', '#'));
			list.Add(new PhonemeRule("êm", "'&IN", ' ', '#'));
			list.Add(new PhonemeRule("êns", "'&IN,S", ' ', '#'));
			list.Add(new PhonemeRule("em", "&IN", ' ', '#'));
			list.Add(new PhonemeRule("ens", "&IN,S", ' ', '#'));
			list.Add(new PhonemeRule("os", "U,S", ' ', '#'));
			list.Add(new PhonemeRule("as", "V,S", ' ', '#'));
			list.Add(new PhonemeRule("es", "@,S", ' ', '#'));
			list.Add(new PhonemeRule("e", "@", 'C', '#'));
			list.Add(new PhonemeRule("s", "S", ' ', 'C'));
			list.Add(new PhonemeRule("s", "S", ' ', '#'));
			list.Add(new PhonemeRule("z", "S", ' ', '#'));
		}
		list.AddRange(new PhonemeRule[43]
		{
			new PhonemeRule("o", "U", ' ', '#'),
			new PhonemeRule("a", "V", ' ', '#'),
			new PhonemeRule("s", "z", 'V', 'V'),
			new PhonemeRule("ou", "o"),
			new PhonemeRule("ei", "eI"),
			new PhonemeRule("ai", "aI"),
			new PhonemeRule("au", "aU"),
			new PhonemeRule("oi", "oI"),
			new PhonemeRule("eu", "eU"),
			new PhonemeRule("iu", "iU"),
			new PhonemeRule("ui", "uI"),
			new PhonemeRule("á", "'A"),
			new PhonemeRule("à", "A"),
			new PhonemeRule("â", "'V"),
			new PhonemeRule("é", "'e"),
			new PhonemeRule("ê", "'e"),
			new PhonemeRule("í", "'i"),
			new PhonemeRule("ó", "'O"),
			new PhonemeRule("ô", "'o"),
			new PhonemeRule("ú", "'u"),
			new PhonemeRule("ü", "u"),
			new PhonemeRule("a", "A"),
			new PhonemeRule("e", "e"),
			new PhonemeRule("i", "i"),
			new PhonemeRule("o", "o"),
			new PhonemeRule("u", "u"),
			new PhonemeRule("j", "Z"),
			new PhonemeRule("y", "i"),
			new PhonemeRule("w", "w"),
			new PhonemeRule("b", "b"),
			new PhonemeRule("d", "d"),
			new PhonemeRule("f", "f"),
			new PhonemeRule("g", "g"),
			new PhonemeRule("k", "k"),
			new PhonemeRule("l", "l"),
			new PhonemeRule("m", "m"),
			new PhonemeRule("n", "n"),
			new PhonemeRule("p", "p"),
			new PhonemeRule("r", "r"),
			new PhonemeRule("s", "s"),
			new PhonemeRule("t", "t"),
			new PhonemeRule("v", "v"),
			new PhonemeRule("z", "z")
		});
		Dictionary<string, string> wordExceptions = new Dictionary<string, string>
		{
			{ "e", "i" },
			{ "o", "U" },
			{ "a", "V" },
			{
				"os",
				_brazilian ? "U,s" : "U,S"
			},
			{
				"as",
				_brazilian ? "V,s" : "V,S"
			},
			{ "um", "u,N" },
			{ "uma", "u,m,V" },
			{
				"de",
				_brazilian ? "dZ,I" : "d,@"
			},
			{
				"que",
				_brazilian ? "k,I" : "k,@"
			},
			{
				"se",
				_brazilian ? "s,I" : "s,@"
			},
			{
				"me",
				_brazilian ? "m,I" : "m,@"
			},
			{
				"te",
				_brazilian ? "tS,I" : "t,@"
			},
			{ "eu", "eU" },
			{ "ou", "o" },
			{ "cinquenta", "s,i,n,k,w,e,n,t,V" },
			{ "obrigado", "o,b,r,i,'g,A,d,U" },
			{ "obrigada", "o,b,r,i,'g,A,d,V" },
			{
				"hoje",
				_brazilian ? "'o,Z,I" : "'o,Z,@"
			},
			{ "exemplo", "e,'z,e,m,p,l,U" },
			{ "exato", "e,'z,A,t,U" },
			{ "próximo", "p,r,'0,s,i,m,U" },
			{ "táxi", "'t,A,k,s,i" },
			{ "perigo", "p,e,'r,i,g,U" },
			{ "cuidado", "k,u,i,'d,A,d,U" },
			{ "mexa", "m,e,S,V" },
			{
				"mexas",
				_brazilian ? "m,e,S,V,s" : "m,e,S,V,S"
			},
			{ "mexer", "m,e,S,e,r" },
			{
				"mexe",
				_brazilian ? "m,e,S,I" : "m,e,S,@"
			},
			{ "mexendo", "m,e,S,e,n,d,U" }
		};
		return new LanguageRuleSet
		{
			stress = StressRule.Portuguese,
			vowels = "aeiouáâãàéêíóôõúü",
			frontVowels = "eiéêí",
			wordExceptions = wordExceptions,
			rules = list.ToArray(),
			numberWords = (int _value) => NumberWordsPortuguese(_value, _brazilian)
		};
	}

	private static bool TryFrenchPluralPhonemes(string _word, LanguageRuleSet _language, out string _phonemes)
	{
		_phonemes = null;
		if (_word.Length < 4 || !_word.EndsWith("s", StringComparison.Ordinal) || _language != languages["fr"])
		{
			return false;
		}
		string text = _word.Substring(0, _word.Length - 1);
		if ("sxz".IndexOf(text[text.Length - 1]) >= 0)
		{
			return false;
		}
		return _language.wordExceptions.TryGetValue(text, out _phonemes);
	}

	private static LanguageRuleSet BuildFrench()
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.vowels = "aeiouyàâéèêëîïôûùœ";
		languageRuleSet.frontVowels = "eiyéèêëîï";
		languageRuleSet.numberWords = NumberWordsFrench;
		languageRuleSet.wordExceptions = new Dictionary<string, string>
		{
			{ "super", "sIp3r" },
			{ "bip", "bip" },
			{ "boup", "bup" },
			{ "woup", "wup" },
			{ "bonjour", "b,0,N,Z,u,r" },
			{ "salut", "s,A,l,I" },
			{ "merci", "m,e,r,s,i" },
			{ "beaucoup", "b,o,k,u" },
			{ "maintenant", "m,&,N,t,@,n,0,N" },
			{ "attention", "A,t,0,N,s,j,o,N" },
			{ "derrière", "d,e,r,j,e,r" },
			{ "gauche", "g,o,S" },
			{ "droite", "d,r,w,A,t" },
			{ "où", "u" },
			{ "ici", "i,s,i" },
			{ "aide", "e,d" },
			{ "aidez", "e,d,e" },
			{ "sauve", "s,o,v" },
			{ "sauvez", "s,o,v,e" },
			{ "fuient", "f,w,i" },
			{ "courent", "k,u,r" },
			{ "meurent", "m,3,r" },
			{ "ouvrent", "u,v,r" },
			{ "ferment", "f,e,r,m" },
			{ "je", "Z,@" },
			{ "le", "l,@" },
			{ "de", "d,@" },
			{ "ce", "s,@" },
			{ "ne", "n,@" },
			{ "me", "m,@" },
			{ "te", "t,@" },
			{ "se", "s,@" },
			{ "que", "k,@" },
			{ "les", "l,e" },
			{ "des", "d,e" },
			{ "mes", "m,e" },
			{ "tes", "t,e" },
			{ "ses", "s,e" },
			{ "est", "e" },
			{ "et", "e" },
			{ "oui", "w,i" },
			{ "il", "i,l" },
			{ "ils", "i,l" },
			{ "ville", "v,i,l" },
			{ "mille", "m,i,l" },
			{ "monsieur", "m,@,s,j,3" },
			{ "femme", "f,A,m" },
			{ "vingt", "v,&,N" },
			{ "vingts", "v,&,N" },
			{ "cent", "s,0,N" },
			{ "cents", "s,0,N" },
			{ "six", "s,i,s" },
			{ "dix", "d,i,s" },
			{ "huit", "w,i,t" },
			{ "soixante", "s,w,A,s,0,N,t" },
			{ "sept", "s,e,t" },
			{ "sud", "s,I,d" },
			{ "fils", "f,i,s" },
			{ "bus", "b,I,s" },
			{ "parlent", "p,A,r,l" },
			{ "arrivent", "A,r,i,v" },
			{ "bougent", "b,u,Z" },
			{ "restent", "r,e,s,t" },
			{ "aident", "e,d" },
			{ "attendent", "A,t,0,N,d" },
			{ "viennent", "v,j,e,n" },
			{ "prennent", "p,r,e,n" },
			{ "veulent", "v,3,l" },
			{ "peuvent", "p,3,v" },
			{ "sont", "s,o,N" },
			{ "ont", "o,N" }
		};
		languageRuleSet.rules = new PhonemeRule[123]
		{
			new PhonemeRule("eaux", "o"),
			new PhonemeRule("eau", "o"),
			new PhonemeRule("aux", "o"),
			new PhonemeRule("au", "o"),
			new PhonemeRule("oux", "u"),
			new PhonemeRule("ou", "u"),
			new PhonemeRule("oin", "w,&,N", ' ', 'N'),
			new PhonemeRule("oi", "w,A"),
			new PhonemeRule("aill", "A,j"),
			new PhonemeRule("euill", "3,j"),
			new PhonemeRule("ails", "A,j", ' ', '#'),
			new PhonemeRule("eils", "e,j", ' ', '#'),
			new PhonemeRule("euils", "3,j", ' ', '#'),
			new PhonemeRule("illes", "i,j", 'C', '#'),
			new PhonemeRule("eill", "e,j"),
			new PhonemeRule("ail", "A,j", ' ', '#'),
			new PhonemeRule("eil", "e,j", ' ', '#'),
			new PhonemeRule("euil", "3,j", ' ', '#'),
			new PhonemeRule("ille", "i,j", 'C', '#'),
			new PhonemeRule("ienn", "j,e,n"),
			new PhonemeRule("ann", "A,n"),
			new PhonemeRule("amm", "A,m"),
			new PhonemeRule("emm", "A,m"),
			new PhonemeRule("enn", "e,n"),
			new PhonemeRule("onn", "o,n"),
			new PhonemeRule("omm", "o,m"),
			new PhonemeRule("inn", "i,n"),
			new PhonemeRule("imm", "i,m"),
			new PhonemeRule("ain", "&,N", ' ', 'N'),
			new PhonemeRule("aim", "&,N", ' ', 'N'),
			new PhonemeRule("ein", "&,N", ' ', 'N'),
			new PhonemeRule("ien", "j,&,N", ' ', 'N'),
			new PhonemeRule("an", "0,N", ' ', 'N'),
			new PhonemeRule("am", "0,N", ' ', 'N'),
			new PhonemeRule("en", "0,N", ' ', 'N'),
			new PhonemeRule("em", "0,N", ' ', 'N'),
			new PhonemeRule("on", "o,N", ' ', 'N'),
			new PhonemeRule("om", "o,N", ' ', 'N'),
			new PhonemeRule("in", "&,N", ' ', 'N'),
			new PhonemeRule("im", "&,N", ' ', 'N'),
			new PhonemeRule("un", "&,N", ' ', 'N'),
			new PhonemeRule("um", "&,N", ' ', 'N'),
			new PhonemeRule("yn", "&,N", ' ', 'N'),
			new PhonemeRule("ym", "&,N", ' ', 'N'),
			new PhonemeRule("tion", "s,j,o,N", ' ', '#'),
			new PhonemeRule("œu", "3"),
			new PhonemeRule("eu", "3"),
			new PhonemeRule("œ", "3"),
			new PhonemeRule("ai", "e"),
			new PhonemeRule("ei", "e"),
			new PhonemeRule("ui", "w,i"),
			new PhonemeRule("bb", "b"),
			new PhonemeRule("dd", "d"),
			new PhonemeRule("ff", "f"),
			new PhonemeRule("kk", "k"),
			new PhonemeRule("ll", "l"),
			new PhonemeRule("mm", "m"),
			new PhonemeRule("pp", "p"),
			new PhonemeRule("rr", "r"),
			new PhonemeRule("ss", "s"),
			new PhonemeRule("tt", "t"),
			new PhonemeRule("s", "z", 'V', 'V'),
			new PhonemeRule("ch", "S"),
			new PhonemeRule("ph", "f"),
			new PhonemeRule("gn", "n,j"),
			new PhonemeRule("qu", "k"),
			new PhonemeRule("q", "k"),
			new PhonemeRule("gu", "g", ' ', 'F'),
			new PhonemeRule("ç", "s"),
			new PhonemeRule("c", "s", ' ', 'F'),
			new PhonemeRule("c", "k"),
			new PhonemeRule("g", "Z", ' ', 'F'),
			new PhonemeRule("j", "Z"),
			new PhonemeRule("h", ""),
			new PhonemeRule("er", "e", 'C', '#'),
			new PhonemeRule("ez", "e", 'C', '#'),
			new PhonemeRule("et", "e", 'C', '#'),
			new PhonemeRule("es", "", 'V', '#'),
			new PhonemeRule("e", "", 'V', '#'),
			new PhonemeRule("es", "", 'C', '#'),
			new PhonemeRule("e", "", 'C', '#'),
			new PhonemeRule("ts", "", ' ', '#'),
			new PhonemeRule("ds", "", ' ', '#'),
			new PhonemeRule("s", "", ' ', '#'),
			new PhonemeRule("t", "", ' ', '#'),
			new PhonemeRule("d", "", ' ', '#'),
			new PhonemeRule("x", "", ' ', '#'),
			new PhonemeRule("z", "", ' ', '#'),
			new PhonemeRule("p", "", ' ', '#'),
			new PhonemeRule("é", "e"),
			new PhonemeRule("è", "e"),
			new PhonemeRule("ê", "e"),
			new PhonemeRule("ë", "e"),
			new PhonemeRule("à", "A"),
			new PhonemeRule("â", "A"),
			new PhonemeRule("î", "i"),
			new PhonemeRule("ï", "i"),
			new PhonemeRule("ô", "o"),
			new PhonemeRule("û", "I"),
			new PhonemeRule("ù", "I"),
			new PhonemeRule("y", "i"),
			new PhonemeRule("a", "A"),
			new PhonemeRule("e", "e", ' ', 'G'),
			new PhonemeRule("e", "@"),
			new PhonemeRule("i", "i"),
			new PhonemeRule("o", "o"),
			new PhonemeRule("u", "I"),
			new PhonemeRule("x", "k,s"),
			new PhonemeRule("w", "v"),
			new PhonemeRule("b", "b"),
			new PhonemeRule("d", "d"),
			new PhonemeRule("f", "f"),
			new PhonemeRule("g", "g"),
			new PhonemeRule("k", "k"),
			new PhonemeRule("l", "l"),
			new PhonemeRule("m", "m"),
			new PhonemeRule("n", "n"),
			new PhonemeRule("p", "p"),
			new PhonemeRule("r", "r"),
			new PhonemeRule("s", "s"),
			new PhonemeRule("t", "t"),
			new PhonemeRule("v", "v"),
			new PhonemeRule("z", "z")
		};
		return languageRuleSet;
	}

	private static List<string> NumberWordsFrench(int _value)
	{
		string[] array = new string[20]
		{
			"zéro", "un", "deux", "trois", "quatre", "cinq", "six", "sept", "huit", "neuf",
			"dix", "onze", "douze", "treize", "quatorze", "quinze", "seize", "dix sept", "dix huit", "dix neuf"
		};
		string[] array2 = new string[5] { "vingt", "trente", "quarante", "cinquante", "soixante" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			list.AddRange((num2 == 1) ? new List<string> { "un" } : NumberWordsFrench(num2));
			list.Add((num != 1000000000) ? ((num2 == 1) ? "million" : "millions") : ((num2 == 1) ? "milliard" : "milliards"));
			_value %= num;
			if (_value > 0)
			{
				list.AddRange(NumberWordsFrench(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			if (_value / 1000 > 1)
			{
				list.AddRange(NumberWordsFrench(_value / 1000));
			}
			list.Add("mille");
			_value %= 1000;
		}
		if (_value >= 100)
		{
			if (_value / 100 > 1)
			{
				list.Add(array[_value / 100]);
			}
			list.Add("cent");
			_value %= 100;
		}
		if (_value >= 80)
		{
			list.Add("quatre");
			list.Add((_value == 80) ? "vingts" : "vingt");
			_value -= 80;
			if (_value > 0)
			{
				list.AddRange(NumberWordsFrench(_value));
			}
		}
		else if (_value >= 60)
		{
			list.Add("soixante");
			_value -= 60;
			if (_value == 1 || _value == 11)
			{
				list.Add("et");
			}
			if (_value > 0)
			{
				list.AddRange(NumberWordsFrench(_value));
			}
		}
		else if (_value >= 20)
		{
			list.Add(array2[_value / 10 - 2]);
			if (_value % 10 == 1)
			{
				list.Add("et");
			}
			if (_value % 10 > 0)
			{
				list.Add(array[_value % 10]);
			}
			_value = 0;
		}
		else if (_value > 0 || list.Count == 0)
		{
			string[] array3 = array[_value].Split(' ');
			foreach (string item in array3)
			{
				list.Add(item);
			}
		}
		return list;
	}

	private static LanguageRuleSet BuildItalian()
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.stress = StressRule.Italian;
		languageRuleSet.vowels = "aeiouàèéìòù";
		languageRuleSet.frontVowels = "eièéì";
		languageRuleSet.numberWords = NumberWordsItalian;
		languageRuleSet.wordExceptions = new Dictionary<string, string>
		{
			{ "sorridere", "sor'ridere" },
			{ "zero", "d,z,'e,r,o" },
			{ "mezzo", "m,'e,d,d,z,o" },
			{ "zaino", "d,z,'aI,n,o" },
			{ "pericolo", "p,e,r,'i,k,o,l,o" },
			{ "subito", "s,'u,b,i,t,o" },
			{ "fermati", "f,'e,r,m,A,t,i" },
			{ "gli", "l,j,i" },
			{ "è", "'e" }
		};
		languageRuleSet.rules = new PhonemeRule[52]
		{
			new PhonemeRule("ch", "k"),
			new PhonemeRule("gh", "g"),
			new PhonemeRule("gli", "l,j", ' ', 'V'),
			new PhonemeRule("gli", "l,j,i"),
			new PhonemeRule("cci", "t,tS", ' ', 'V'),
			new PhonemeRule("cc", "t,tS", ' ', 'F'),
			new PhonemeRule("ggi", "d,dZ", ' ', 'V'),
			new PhonemeRule("gg", "d,dZ", ' ', 'F'),
			new PhonemeRule("gn", "n,j"),
			new PhonemeRule("sci", "S", ' ', 'V'),
			new PhonemeRule("sc", "S", ' ', 'F'),
			new PhonemeRule("ci", "tS", ' ', 'V'),
			new PhonemeRule("c", "tS", ' ', 'F'),
			new PhonemeRule("gi", "dZ", ' ', 'V'),
			new PhonemeRule("g", "dZ", ' ', 'F'),
			new PhonemeRule("qu", "k,w"),
			new PhonemeRule("uo", "w,o"),
			new PhonemeRule("zione", "t,s,j,o,n,e", ' ', '#'),
			new PhonemeRule("zioni", "t,s,j,o,n,i", ' ', '#'),
			new PhonemeRule("zz", "t,t,s"),
			new PhonemeRule("z", "t,s"),
			new PhonemeRule("h", ""),
			new PhonemeRule("à", "'A"),
			new PhonemeRule("è", "'e"),
			new PhonemeRule("é", "'e"),
			new PhonemeRule("ì", "'i"),
			new PhonemeRule("ò", "'O"),
			new PhonemeRule("ù", "'u"),
			new PhonemeRule("a", "A"),
			new PhonemeRule("e", "e"),
			new PhonemeRule("i", "i"),
			new PhonemeRule("o", "o"),
			new PhonemeRule("u", "u"),
			new PhonemeRule("j", "j"),
			new PhonemeRule("y", "i"),
			new PhonemeRule("x", "k,s"),
			new PhonemeRule("w", "v"),
			new PhonemeRule("b", "b"),
			new PhonemeRule("c", "k"),
			new PhonemeRule("d", "d"),
			new PhonemeRule("f", "f"),
			new PhonemeRule("g", "g"),
			new PhonemeRule("k", "k"),
			new PhonemeRule("l", "l"),
			new PhonemeRule("m", "m"),
			new PhonemeRule("n", "n"),
			new PhonemeRule("p", "p"),
			new PhonemeRule("q", "k"),
			new PhonemeRule("r", "r"),
			new PhonemeRule("s", "s"),
			new PhonemeRule("t", "t"),
			new PhonemeRule("v", "v")
		};
		return languageRuleSet;
	}

	private static List<string> NumberWordsItalian(int _value)
	{
		string[] array = new string[20]
		{
			"zero", "uno", "due", "tre", "quattro", "cinque", "sei", "sette", "otto", "nove",
			"dieci", "undici", "dodici", "tredici", "quattordici", "quindici", "sedici", "diciassette", "diciotto", "diciannove"
		};
		string[] array2 = new string[8] { "venti", "trenta", "quaranta", "cinquanta", "sessanta", "settanta", "ottanta", "novanta" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			list.AddRange((num2 == 1) ? new List<string> { "un" } : NumberWordsItalian(num2));
			list.Add((num != 1000000000) ? ((num2 == 1) ? "milione" : "milioni") : ((num2 == 1) ? "miliardo" : "miliardi"));
			_value %= num;
			if (_value > 0)
			{
				list.AddRange(NumberWordsItalian(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			if (_value / 1000 > 1)
			{
				list.AddRange(NumberWordsItalian(_value / 1000));
				list.Add("mila");
			}
			else
			{
				list.Add("mille");
			}
			_value %= 1000;
		}
		if (_value >= 100)
		{
			if (_value / 100 > 1)
			{
				list.Add(array[_value / 100]);
			}
			list.Add((_value % 100 >= 80 && _value % 100 < 90) ? "cent" : "cento");
			_value %= 100;
		}
		if (_value >= 20)
		{
			string text = array2[_value / 10 - 2];
			if (_value % 10 == 1 || _value % 10 == 8)
			{
				text = text.Substring(0, text.Length - 1);
			}
			list.Add(text);
			_value %= 10;
		}
		if (_value > 0 || list.Count == 0)
		{
			list.Add(array[_value]);
		}
		return new List<string> { string.Concat(list) };
	}

	private static LanguageRuleSet BuildGerman()
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.vowels = "aeiouyäöü";
		languageRuleSet.frontVowels = "eiyäöü";
		languageRuleSet.numberWords = NumberWordsGerman;
		languageRuleSet.wordExceptions = new Dictionary<string, string>
		{
			{ "update", "'VpdeIt" },
			{ "vielleicht", "f,i,l,aI,h,t" },
			{ "viele", "f,i,l,@" },
			{ "viel", "f,i,l" },
			{ "vier", "f,i,r" },
			{ "weg", "v,e,k" },
			{ "weggelaufen", "v,e,k,g,@,l,aU,f,@,n" },
			{ "wieder", "v,i,d,3" },
			{ "seid", "z,aI,t" },
			{ "sind", "z,I,n,t" },
			{ "sieben", "z,i,b,@,n" },
			{ "zehn", "t,s,e,n" },
			{ "sechzehn", "z,e,h,t,s,e,n" },
			{ "siebzehn", "z,i,p,t,s,e,n" },
			{ "vierzig", "f,I,r,t,s,I,h" },
			{ "ich", "I,h" },
			{ "es", "e,s" },
			{ "das", "d,&,s" },
			{ "was", "v,&,s" },
			{ "man", "m,&,n" },
			{ "an", "&,n" },
			{ "am", "&,m" },
			{ "ab", "&,p" },
			{ "in", "I,n" },
			{ "im", "I,m" },
			{ "um", "U,m" },
			{ "von", "f,0,n" },
			{ "vom", "f,0,m" },
			{ "ein", "aI,n" },
			{ "eins", "aI,n,s" }
		};
		languageRuleSet.rules = new PhonemeRule[68]
		{
			new PhonemeRule("b", "p", ' ', '#'),
			new PhonemeRule("d", "t", ' ', '#'),
			new PhonemeRule("g", "k", ' ', '#'),
			new PhonemeRule("tsch", "tS"),
			new PhonemeRule("sch", "S"),
			new PhonemeRule("chs", "k,s"),
			new PhonemeRule("ch", "x", 'a'),
			new PhonemeRule("ch", "x", 'o'),
			new PhonemeRule("ch", "x", 'u'),
			new PhonemeRule("ch", "h"),
			new PhonemeRule("ck", "k"),
			new PhonemeRule("pf", "p,f"),
			new PhonemeRule("ph", "f"),
			new PhonemeRule("qu", "k,v"),
			new PhonemeRule("tz", "t,s"),
			new PhonemeRule("z", "t,s"),
			new PhonemeRule("sp", "S,p", '#'),
			new PhonemeRule("st", "S,t", '#'),
			new PhonemeRule("ng", "N"),
			new PhonemeRule("ei", "aI"),
			new PhonemeRule("ai", "aI"),
			new PhonemeRule("ie", "i"),
			new PhonemeRule("äu", "oI"),
			new PhonemeRule("eu", "oI"),
			new PhonemeRule("au", "aU"),
			new PhonemeRule("ig", "I,h", ' ', '#'),
			new PhonemeRule("er", "3", 'C', '#'),
			new PhonemeRule("en", "@,n", 'C', '#'),
			new PhonemeRule("h", "", 'V', 'V'),
			new PhonemeRule("h", "", 'V', 'C'),
			new PhonemeRule("h", "", 'V', '#'),
			new PhonemeRule("h", "h"),
			new PhonemeRule("s", "z", '#', 'V'),
			new PhonemeRule("s", "z", 'V', 'V'),
			new PhonemeRule("ß", "s"),
			new PhonemeRule("v", "f"),
			new PhonemeRule("w", "v"),
			new PhonemeRule("c", "k"),
			new PhonemeRule("y", "I"),
			new PhonemeRule("a", "&", ' ', 'G'),
			new PhonemeRule("a", "A"),
			new PhonemeRule("ä", "e"),
			new PhonemeRule("e", "@", 'C', '#'),
			new PhonemeRule("e", "e", ' ', 'G'),
			new PhonemeRule("e", "ee"),
			new PhonemeRule("i", "I", ' ', 'G'),
			new PhonemeRule("i", "i"),
			new PhonemeRule("o", "0", ' ', 'G'),
			new PhonemeRule("o", "o"),
			new PhonemeRule("ö", "3"),
			new PhonemeRule("u", "U", ' ', 'G'),
			new PhonemeRule("u", "u"),
			new PhonemeRule("ü", "I"),
			new PhonemeRule("x", "k,s"),
			new PhonemeRule("b", "b"),
			new PhonemeRule("d", "d"),
			new PhonemeRule("f", "f"),
			new PhonemeRule("g", "g"),
			new PhonemeRule("j", "j"),
			new PhonemeRule("k", "k"),
			new PhonemeRule("l", "l"),
			new PhonemeRule("m", "m"),
			new PhonemeRule("n", "n"),
			new PhonemeRule("p", "p"),
			new PhonemeRule("q", "k"),
			new PhonemeRule("r", "r"),
			new PhonemeRule("s", "s"),
			new PhonemeRule("t", "t")
		};
		return languageRuleSet;
	}

	private static List<string> NumberWordsGerman(int _value)
	{
		string[] array = new string[20]
		{
			"null", "eins", "zwei", "drei", "vier", "fünf", "sechs", "sieben", "acht", "neun",
			"zehn", "elf", "zwölf", "dreizehn", "vierzehn", "fünfzehn", "sechzehn", "siebzehn", "achtzehn", "neunzehn"
		};
		string[] array2 = new string[8] { "zwanzig", "dreißig", "vierzig", "fünfzig", "sechzig", "siebzig", "achtzig", "neunzig" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			list.AddRange((num2 == 1) ? new List<string> { "eine" } : NumberWordsGerman(num2));
			if (list[list.Count - 1] == "eins")
			{
				list[list.Count - 1] = "eine";
			}
			list.Add((num != 1000000000) ? ((num2 == 1) ? "million" : "millionen") : ((num2 == 1) ? "milliarde" : "milliarden"));
			_value %= num;
			if (_value > 0)
			{
				list.AddRange(NumberWordsGerman(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			if (_value / 1000 > 1)
			{
				list.AddRange(NumberWordsGerman(_value / 1000));
				if (list[list.Count - 1] == "eins")
				{
					list[list.Count - 1] = "ein";
				}
			}
			else
			{
				list.Add("ein");
			}
			list.Add("tausend");
			_value %= 1000;
		}
		if (_value >= 100)
		{
			if (_value / 100 > 1)
			{
				list.Add(array[_value / 100]);
			}
			else
			{
				list.Add("ein");
			}
			list.Add("hundert");
			_value %= 100;
		}
		if (_value >= 20)
		{
			if (_value % 10 > 0)
			{
				list.Add((_value % 10 == 1) ? "ein" : array[_value % 10]);
				list.Add("und");
			}
			list.Add(array2[_value / 10 - 2]);
			_value = 0;
		}
		else if (_value > 0 || list.Count == 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static LanguageRuleSet BuildSpanish(bool _spain)
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.stress = StressRule.Spanish;
		languageRuleSet.vowels = "aeiouáéíóúü";
		languageRuleSet.frontVowels = "eiéí";
		languageRuleSet.numberWords = NumberWordsSpanish;
		languageRuleSet.wordExceptions = new Dictionary<string, string>
		{
			{ "y", "i" },
			{ "el", "e,l" },
			{ "en", "e,n" },
			{ "es", "e,s" },
			{ "un", "u,n" }
		};
		languageRuleSet.rules = new PhonemeRule[42]
		{
			new PhonemeRule("ñ", "n,j"),
			new PhonemeRule("ll", "j"),
			new PhonemeRule("ch", "tS"),
			new PhonemeRule("qu", "k", ' ', 'F'),
			new PhonemeRule("gü", "g,w"),
			new PhonemeRule("gu", "g", ' ', 'F'),
			new PhonemeRule("g", "h", ' ', 'F'),
			new PhonemeRule("j", "h"),
			new PhonemeRule("rr", "r"),
			new PhonemeRule("v", "b"),
			new PhonemeRule("z", _spain ? "T" : "s"),
			new PhonemeRule("c", _spain ? "T" : "s", ' ', 'F'),
			new PhonemeRule("c", "k"),
			new PhonemeRule("h", ""),
			new PhonemeRule("x", "k,s"),
			new PhonemeRule("y", "i", ' ', '#'),
			new PhonemeRule("y", "j"),
			new PhonemeRule("á", "'A"),
			new PhonemeRule("é", "'e"),
			new PhonemeRule("í", "'i"),
			new PhonemeRule("ó", "'o"),
			new PhonemeRule("ú", "'u"),
			new PhonemeRule("ü", "u"),
			new PhonemeRule("a", "A"),
			new PhonemeRule("e", "e"),
			new PhonemeRule("i", "i"),
			new PhonemeRule("o", "o"),
			new PhonemeRule("u", "u"),
			new PhonemeRule("w", "w"),
			new PhonemeRule("b", "b"),
			new PhonemeRule("d", "d"),
			new PhonemeRule("f", "f"),
			new PhonemeRule("g", "g"),
			new PhonemeRule("k", "k"),
			new PhonemeRule("l", "l"),
			new PhonemeRule("m", "m"),
			new PhonemeRule("n", "n"),
			new PhonemeRule("p", "p"),
			new PhonemeRule("q", "k"),
			new PhonemeRule("r", "r"),
			new PhonemeRule("s", "s"),
			new PhonemeRule("t", "t")
		};
		return languageRuleSet;
	}

	private static void NumberWordsSpanishBeforeScale(List<string> _words)
	{
		if (_words.Count != 0)
		{
			if (_words[_words.Count - 1] == "uno")
			{
				_words[_words.Count - 1] = "un";
			}
			if (_words[_words.Count - 1] == "veintiuno")
			{
				_words[_words.Count - 1] = "veintiún";
			}
		}
	}

	private static List<string> NumberWordsSpanish(int _value)
	{
		string[] array = new string[20]
		{
			"cero", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve",
			"diez", "once", "doce", "trece", "catorce", "quince", "dieciséis", "diecisiete", "dieciocho", "diecinueve"
		};
		string[] array2 = new string[8] { "veinte", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa" };
		string[] array3 = new string[9] { "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos", "ochocientos", "novecientos" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = _value / 1000000;
			list.AddRange(NumberWordsSpanish(num));
			NumberWordsSpanishBeforeScale(list);
			list.Add((num == 1) ? "millón" : "millones");
			_value %= 1000000;
			if (_value > 0)
			{
				list.AddRange(NumberWordsSpanish(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			if (_value / 1000 > 1)
			{
				list.AddRange(NumberWordsSpanish(_value / 1000));
			}
			NumberWordsSpanishBeforeScale(list);
			list.Add("mil");
			_value %= 1000;
		}
		if (_value >= 100)
		{
			if (_value == 100)
			{
				list.Add("cien");
				_value = 0;
			}
			else
			{
				list.Add(array3[_value / 100 - 1]);
				_value %= 100;
			}
		}
		if (_value >= 30)
		{
			list.Add(array2[_value / 10 - 2]);
			if (_value % 10 > 0)
			{
				list.Add("y");
				list.Add(array[_value % 10]);
			}
			_value = 0;
		}
		else if (_value >= 20)
		{
			if (_value == 20)
			{
				list.Add("veinte");
			}
			else
			{
				list.Add(_value switch
				{
					26 => "veintiséis", 
					23 => "veintitrés", 
					22 => "veintidós", 
					_ => "veinti" + array[_value % 10], 
				});
			}
			_value = 0;
		}
		else if (_value > 0 || list.Count == 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static bool ContainsCyrillic(string _word)
	{
		foreach (char c2 in _word)
		{
			if (c2 >= 'Ѐ' && c2 <= 'ӿ')
			{
				return true;
			}
		}
		return false;
	}

	private static bool ContainsUkrainianLetters(string _word)
	{
		string text = _word.ToLowerInvariant();
		foreach (char c2 in text)
		{
			if (c2 == 'і' || c2 == 'ї' || c2 == 'є' || c2 == 'ґ')
			{
				return true;
			}
		}
		return false;
	}

	private static LanguageRuleSet BuildRussian()
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.wordStress = StressTable("банкро\u0301тство ви\u0301жу вме\u0301сте внутри\u0301 волше\u0301бник гусёнок де\u0301лает де\u0301лаешь де\u0301лать де\u0301лаю дели\u0301ться заба\u0301вный запуска\u0301ет заставля\u0301ют зе\u0301лье зе\u0301льем зе\u0301лью зна\u0301ешь ка\u0301ждый ка\u0301жется ката\u0301ться когда\u0301 любви\u0301 люби\u0301мое люби\u0301мый ме\u0301га мечта\u0301 могу\u0301 моё мы\u0301сли мы\u0301сль налоговика\u0301 обновле\u0301ние обожа\u0301ю объявля\u0301ю одна\u0301 переста\u0301ть пое\u0301хать пора\u0301довать после\u0301днее прекра\u0301сна признаю\u0301сь про\u0301сто мила\u0301шка очарова\u0301тельное пощекота\u0301ть та\u0301нец чу\u0301вства са\u0301мая светле\u0301е секре\u0301тами се\u0301рдце ска\u0301чивать сла\u0301бость сно\u0301ва сокро\u0301вище стаби\u0301льная су\u0301пер сча\u0301стливым танцу\u0301ю тебе\u0301 теле\u0301жке те\u0301рпится тобо\u0301й улу\u0301чшенная улыба\u0301ться улы\u0301бка фина\u0301нсово хочу\u0301 чуде\u0301сным э\u0301тим э\u0301то э\u0301том э\u0301тому япо\u0301нию маши\u0301на маши\u0301ны рабо\u0301та рабо\u0301тать краси\u0301вый краси\u0301вая хоро\u0301ший хорошо\u0301 интере\u0301сный письмо\u0301 чита\u0301ть чита\u0301ю чита\u0301ет чита\u0301ем кни\u0301га кни\u0301ги го\u0301род города\u0301");
		languageRuleSet.reduceUnstressedO = true;
		languageRuleSet.vowels = "аеёиоуыэюя";
		languageRuleSet.frontVowels = "еёию";
		languageRuleSet.numberWords = NumberWordsRussian;
		languageRuleSet.wordExceptions = new Dictionary<string, string>
		{
			{ "помоги", "p,A,m,A,g,'i" },
			{ "помогите", "p,A,m,A,g,'i,t,j,e" },
			{ "помощь", "p,'o,m,A,S" },
			{ "спасибо", "s,p,A,s,'i,b,A" },
			{ "пожалуйста", "p,A,Z,'A,l,U,s,t,A" },
			{ "осторожно", "A,s,t,A,r,'o,Z,n,A" },
			{ "сзади", "z,z,'A,d,j,i" },
			{ "назад", "n,A,z,'A,t" },
			{ "слева", "s,l,j,'e,v,A" },
			{ "справа", "s,p,r,'A,v,A" },
			{ "вперёд", "f,p,j,i,r,j,'o,t" },
			{ "вперед", "f,p,j,i,r,j,'o,t" },
			{ "сюда", "s,j,U,d,'A" },
			{ "тебя", "t,j,i,b,j,'A" },
			{ "меня", "m,j,i,n,j,'A" },
			{ "не", "n,j,e" },
			{ "нет", "n,j,e,t" },
			{ "дверь", "d,v,j,e,r,j" },
			{ "день", "d,j,e,n,j" },
			{ "беги", "b,j,i,g,'i" },
			{ "бегите", "b,j,i,g,'i,t,j,e" },
			{ "нельзя", "n,j,i,l,j,z,j,'A" },
			{ "сейчас", "S,j,i,tS,'A,s" },
			{ "что", "S,t,o" },
			{ "его", "j,e,v,o" },
			{ "сегодня", "s,i,v,o,d,n,j,A" },
			{ "здравствуйте", "z,d,r,A,s,t,v,u,j,t,e" }
		};
		languageRuleSet.rules = new PhonemeRule[48]
		{
			new PhonemeRule("ться", "t,s,A"),
			new PhonemeRule("тся", "t,s,A"),
			new PhonemeRule("рдц", "r,t,s"),
			new PhonemeRule("ого", "o,v,o", ' ', '#'),
			new PhonemeRule("его", "j,e,v,o", ' ', '#'),
			new PhonemeRule("б", "p", ' ', '#'),
			new PhonemeRule("в", "f", ' ', '#'),
			new PhonemeRule("г", "k", ' ', '#'),
			new PhonemeRule("д", "t", ' ', '#'),
			new PhonemeRule("з", "s", ' ', '#'),
			new PhonemeRule("ж", "S", ' ', '#'),
			new PhonemeRule("щ", "S"),
			new PhonemeRule("ш", "S"),
			new PhonemeRule("ж", "Z"),
			new PhonemeRule("ч", "tS"),
			new PhonemeRule("ц", "t,s"),
			new PhonemeRule("х", "x"),
			new PhonemeRule("е", "j,e"),
			new PhonemeRule("ё", "j,o"),
			new PhonemeRule("ю", "j,u"),
			new PhonemeRule("я", "j,A"),
			new PhonemeRule("а", "A"),
			new PhonemeRule("и", "i"),
			new PhonemeRule("о", "o"),
			new PhonemeRule("у", "u"),
			new PhonemeRule("ы", "I"),
			new PhonemeRule("э", "e"),
			new PhonemeRule("й", "j"),
			new PhonemeRule("ье", "j,e"),
			new PhonemeRule("ьё", "j,o"),
			new PhonemeRule("ью", "j,u"),
			new PhonemeRule("ья", "j,A"),
			new PhonemeRule("ь", "j"),
			new PhonemeRule("ъ", ""),
			new PhonemeRule("б", "b"),
			new PhonemeRule("в", "v"),
			new PhonemeRule("г", "g"),
			new PhonemeRule("д", "d"),
			new PhonemeRule("з", "z"),
			new PhonemeRule("к", "k"),
			new PhonemeRule("л", "l"),
			new PhonemeRule("м", "m"),
			new PhonemeRule("н", "n"),
			new PhonemeRule("п", "p"),
			new PhonemeRule("р", "r"),
			new PhonemeRule("с", "s"),
			new PhonemeRule("т", "t"),
			new PhonemeRule("ф", "f")
		};
		return languageRuleSet;
	}

	private static List<string> NumberWordsRussian(int _value)
	{
		string[] array = new string[20]
		{
			"ноль", "один", "два", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять",
			"десять", "одиннадцать", "двенадцать", "тринадцать", "четырнадцать", "пятнадцать", "шестнадцать", "семнадцать", "восемнадцать", "девятнадцать"
		};
		string[] array2 = new string[8] { "двадцать", "тридцать", "сорок", "пятьдесят", "шестьдесят", "семьдесят", "восемьдесят", "девяносто" };
		string[] array3 = new string[9] { "сто", "двести", "триста", "четыреста", "пятьсот", "шестьсот", "семьсот", "восемьсот", "девятьсот" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			int num3 = num2 % 100;
			int num4 = num2 % 10;
			string[] array4 = ((num != 1000000000) ? new string[3] { "миллион", "миллиона", "миллионов" } : new string[3] { "миллиард", "миллиарда", "миллиардов" });
			list.AddRange(NumberWordsRussian(num2));
			list.Add((num4 == 1 && num3 != 11) ? array4[0] : ((num4 >= 2 && num4 <= 4 && (num3 < 12 || num3 > 14)) ? array4[1] : array4[2]));
			_value %= num;
			if (_value > 0)
			{
				list.AddRange(NumberWordsRussian(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			int num5 = _value / 1000;
			int num6 = num5 % 100;
			int num7 = num5 % 10;
			if (num5 > 1)
			{
				list.AddRange(NumberWordsRussian(num5));
				if (num6 < 11 || num6 > 14)
				{
					if (num7 == 1)
					{
						list[list.Count - 1] = "одна";
					}
					if (num7 == 2)
					{
						list[list.Count - 1] = "две";
					}
				}
			}
			list.Add((num7 == 1 && num6 != 11) ? "тысяча" : ((num7 >= 2 && num7 <= 4 && (num6 < 12 || num6 > 14)) ? "тысячи" : "тысяч"));
			_value %= 1000;
		}
		if (_value >= 100)
		{
			list.Add(array3[_value / 100 - 1]);
			_value %= 100;
		}
		if (_value >= 20)
		{
			list.Add(array2[_value / 10 - 2]);
			_value %= 10;
		}
		if (_value > 0 || list.Count == 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static LanguageRuleSet BuildUkrainian()
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.wordStress = StressTable("банкру\u0301тство ба\u0301чу бу\u0301ти всміха\u0301тися візку\u0301 гусеня\u0301 дочека\u0301тися ду\u0301мка думки\u0301 діли\u0301тися життя\u0301 заванта\u0301жувати запуска\u0301є здає\u0301ться зму\u0301шують зна\u0301єш зно\u0301ву зізнаю\u0301ся зі\u0301лля зі\u0301ллям ката\u0301тися коли\u0301 коха\u0301нні куме\u0301дне ме\u0301га мене\u0301 мо\u0301жу моє\u0301 мрі\u0301я найбі\u0301льш на\u0301че обожню\u0301ю оголо\u0301шую оно\u0301влення оста\u0301ннє переста\u0301ти податкі\u0301вця поті\u0301шити пої\u0301хати прекра\u0301сне про\u0301сто ра\u0301зом роби\u0301ти ро\u0301бить ро\u0301биш роблю\u0301 мила\u0301шка полоскота\u0301ти почуття\u0301 та\u0301нець чарі\u0301вне сама\u0301 світлі\u0301шим секре\u0301тами се\u0301рце сла\u0301бкість стабі\u0301льна су\u0301пер танцю\u0301ю тебе\u0301 тобо\u0301ю удоскона\u0301лена улю\u0301блене улю\u0301блений усере\u0301дині усмі\u0301шка фіна\u0301нсово хо\u0301чу цьо\u0301го чарівни\u0301к че\u0301рез чудо\u0301вим щасли\u0301вим щоразу\u0301 япо\u0301нії маши\u0301на маши\u0301ни робо\u0301та працюва\u0301ти працю\u0301ю га\u0301рний га\u0301рна до\u0301брий до\u0301бре ціка\u0301вий листа\u0301 чита\u0301ти чита\u0301ю чита\u0301є чита\u0301ємо кни\u0301га кни\u0301ги мі\u0301сто міста\u0301");
		languageRuleSet.vowels = "аеєиіїоуюя";
		languageRuleSet.frontVowels = "еєіїю";
		languageRuleSet.numberWords = NumberWordsUkrainian;
		languageRuleSet.wordExceptions = new Dictionary<string, string>
		{
			{ "допоможи", "d,o,p,o,m,o,Z,'I" },
			{ "допоможіть", "d,o,p,o,m,o,Z,'i,t,j" },
			{ "дякую", "d,j,'A,k,u,j,u" },
			{ "обережно", "o,b,e,r,'e,Z,n,o" },
			{ "ззаду", "z,z,'A,d,u" },
			{ "ліворуч", "l,j,i,v,'o,r,u,tS" },
			{ "праворуч", "p,r,A,v,'o,r,u,tS" },
			{ "вперед", "v,p,e,r,'e,d" },
			{ "назад", "n,A,z,'A,d" },
			{ "сюди", "s,j,u,d,'I" },
			{ "зараз", "z,'A,r,A,z" },
			{ "двері", "d,v,'e,r,j,i" },
			{ "день", "d,j,e,n,j" },
			{ "біжи", "b,j,i,Z,'I" },
			{ "будь", "b,u,d,j" }
		};
		languageRuleSet.rules = new PhonemeRule[36]
		{
			new PhonemeRule("щ", "S,tS"),
			new PhonemeRule("ш", "S"),
			new PhonemeRule("ж", "Z"),
			new PhonemeRule("ч", "tS"),
			new PhonemeRule("ц", "t,s"),
			new PhonemeRule("х", "x"),
			new PhonemeRule("г", "h"),
			new PhonemeRule("ґ", "g"),
			new PhonemeRule("є", "j,e"),
			new PhonemeRule("ю", "j,u"),
			new PhonemeRule("я", "j,A"),
			new PhonemeRule("ї", "j,i"),
			new PhonemeRule("і", "i"),
			new PhonemeRule("и", "I"),
			new PhonemeRule("е", "e"),
			new PhonemeRule("а", "A"),
			new PhonemeRule("о", "o"),
			new PhonemeRule("у", "u"),
			new PhonemeRule("й", "j"),
			new PhonemeRule("ьє", "j,e"),
			new PhonemeRule("ью", "j,u"),
			new PhonemeRule("ья", "j,A"),
			new PhonemeRule("ь", "j"),
			new PhonemeRule("б", "b"),
			new PhonemeRule("в", "v"),
			new PhonemeRule("д", "d"),
			new PhonemeRule("з", "z"),
			new PhonemeRule("к", "k"),
			new PhonemeRule("л", "l"),
			new PhonemeRule("м", "m"),
			new PhonemeRule("н", "n"),
			new PhonemeRule("п", "p"),
			new PhonemeRule("р", "r"),
			new PhonemeRule("с", "s"),
			new PhonemeRule("т", "t"),
			new PhonemeRule("ф", "f")
		};
		return languageRuleSet;
	}

	private static List<string> NumberWordsUkrainian(int _value)
	{
		string[] array = new string[20]
		{
			"нуль", "один", "два", "три", "чотири", "пять", "шість", "сім", "вісім", "девять",
			"десять", "одинадцять", "дванадцять", "тринадцять", "чотирнадцять", "пятнадцять", "шістнадцять", "сімнадцять", "вісімнадцять", "девятнадцять"
		};
		string[] array2 = new string[8] { "двадцять", "тридцять", "сорок", "пятдесят", "шістдесят", "сімдесят", "вісімдесят", "девяносто" };
		string[] array3 = new string[9] { "сто", "двісті", "триста", "чотириста", "пятсот", "шістсот", "сімсот", "вісімсот", "девятсот" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			int num3 = num2 % 100;
			int num4 = num2 % 10;
			string[] array4 = ((num != 1000000000) ? new string[3] { "мільйон", "мільйони", "мільйонів" } : new string[3] { "мільярд", "мільярди", "мільярдів" });
			list.AddRange(NumberWordsUkrainian(num2));
			list.Add((num4 == 1 && num3 != 11) ? array4[0] : ((num4 >= 2 && num4 <= 4 && (num3 < 12 || num3 > 14)) ? array4[1] : array4[2]));
			_value %= num;
			if (_value > 0)
			{
				list.AddRange(NumberWordsUkrainian(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			int num5 = _value / 1000;
			int num6 = num5 % 100;
			int num7 = num5 % 10;
			if (num5 > 1)
			{
				list.AddRange(NumberWordsUkrainian(num5));
				if (num6 < 11 || num6 > 14)
				{
					if (num7 == 1)
					{
						list[list.Count - 1] = "одна";
					}
					if (num7 == 2)
					{
						list[list.Count - 1] = "дві";
					}
				}
			}
			list.Add((num7 == 1 && num6 != 11) ? "тисяча" : ((num7 >= 2 && num7 <= 4 && (num6 < 12 || num6 > 14)) ? "тисячі" : "тисяч"));
			_value %= 1000;
		}
		if (_value >= 100)
		{
			list.Add(array3[_value / 100 - 1]);
			_value %= 100;
		}
		if (_value >= 20)
		{
			list.Add(array2[_value / 10 - 2]);
			_value %= 10;
		}
		if (_value > 0 || list.Count == 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static LanguageRuleSet BuildTurkish()
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.stress = StressRule.Final;
		languageRuleSet.vowels = "aeıioöuüâîû";
		languageRuleSet.frontVowels = "eiöüî";
		languageRuleSet.numberWords = NumberWordsTurkish;
		languageRuleSet.wordExceptions = new Dictionary<string, string>
		{
			{ "değil", "d,e,j,I,l" },
			{ "değilim", "d,e,j,I,l,I,m" },
			{ "değilsin", "d,e,j,I,l,s,I,n" },
			{ "değiliz", "d,e,j,I,l,I,z" },
			{ "eğer", "e,j,e,r" },
			{ "diğer", "d,I,j,e,r" },
			{ "değer", "d,e,j,e,r" }
		};
		languageRuleSet.rules = new PhonemeRule[43]
		{
			new PhonemeRule("â", "A"),
			new PhonemeRule("î", "i"),
			new PhonemeRule("û", "u"),
			new PhonemeRule("ç", "tS"),
			new PhonemeRule("ş", "S"),
			new PhonemeRule("c", "dZ"),
			new PhonemeRule("j", "Z"),
			new PhonemeRule("ağ", "AA", ' ', 'N'),
			new PhonemeRule("eğ", "ee", ' ', 'N'),
			new PhonemeRule("ığ", "@@", ' ', 'N'),
			new PhonemeRule("oğ", "oo", ' ', 'N'),
			new PhonemeRule("uğ", "uu", ' ', 'N'),
			new PhonemeRule("öğ", "3", ' ', 'N'),
			new PhonemeRule("üğ", "UU", ' ', 'N'),
			new PhonemeRule("iğ", "ii", ' ', 'N'),
			new PhonemeRule("ğ", ""),
			new PhonemeRule("y", "j"),
			new PhonemeRule("ı", "@"),
			new PhonemeRule("i", "I"),
			new PhonemeRule("ö", "3"),
			new PhonemeRule("ü", "U"),
			new PhonemeRule("a", "A"),
			new PhonemeRule("e", "e"),
			new PhonemeRule("o", "o"),
			new PhonemeRule("u", "U"),
			new PhonemeRule("w", "v"),
			new PhonemeRule("q", "k"),
			new PhonemeRule("x", "k,s"),
			new PhonemeRule("b", "b"),
			new PhonemeRule("d", "d"),
			new PhonemeRule("f", "f"),
			new PhonemeRule("g", "g"),
			new PhonemeRule("h", "h"),
			new PhonemeRule("k", "k"),
			new PhonemeRule("l", "l"),
			new PhonemeRule("m", "m"),
			new PhonemeRule("n", "n"),
			new PhonemeRule("p", "p"),
			new PhonemeRule("r", "r"),
			new PhonemeRule("s", "s"),
			new PhonemeRule("t", "t"),
			new PhonemeRule("v", "v"),
			new PhonemeRule("z", "z")
		};
		return languageRuleSet;
	}

	private static List<string> NumberWordsTurkish(int _value)
	{
		string[] array = new string[10] { "sıfır", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz" };
		string[] array2 = new string[9] { "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int value = _value / num;
			list.AddRange(NumberWordsTurkish(value));
			list.Add((num == 1000000000) ? "milyar" : "milyon");
			_value %= num;
			if (_value > 0)
			{
				list.AddRange(NumberWordsTurkish(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			if (_value / 1000 > 1)
			{
				list.AddRange(NumberWordsTurkish(_value / 1000));
			}
			list.Add("bin");
			_value %= 1000;
		}
		if (_value >= 100)
		{
			if (_value / 100 > 1)
			{
				list.Add(array[_value / 100]);
			}
			list.Add("yüz");
			_value %= 100;
		}
		if (_value >= 10)
		{
			list.Add(array2[_value / 10 - 1]);
			_value %= 10;
		}
		if (_value > 0 || list.Count == 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static LanguageRuleSet BuildPolish()
	{
		LanguageRuleSet languageRuleSet = new LanguageRuleSet();
		languageRuleSet.stress = StressRule.Penultimate;
		languageRuleSet.vowels = "aąeęioóuy";
		languageRuleSet.frontVowels = "eiy";
		languageRuleSet.numberWords = NumberWordsPolish;
		languageRuleSet.wordExceptions = new Dictionary<string, string>
		{
			{ "się", "S,e" },
			{ "co", "t,s,o" }
		};
		languageRuleSet.rules = new PhonemeRule[76]
		{
			new PhonemeRule("dź", "tS", ' ', '#'),
			new PhonemeRule("dż", "tS", ' ', '#'),
			new PhonemeRule("dz", "t,s", ' ', '#'),
			new PhonemeRule("rz", "S", ' ', '#'),
			new PhonemeRule("b", "p", ' ', '#'),
			new PhonemeRule("d", "t", ' ', '#'),
			new PhonemeRule("g", "k", ' ', '#'),
			new PhonemeRule("w", "f", ' ', '#'),
			new PhonemeRule("z", "s", ' ', '#'),
			new PhonemeRule("ź", "S", ' ', '#'),
			new PhonemeRule("ż", "S", ' ', '#'),
			new PhonemeRule("dzi", "dZ", ' ', 'V'),
			new PhonemeRule("dzi", "dZ,i"),
			new PhonemeRule("dź", "dZ"),
			new PhonemeRule("dż", "dZ"),
			new PhonemeRule("dz", "d,z"),
			new PhonemeRule("sz", "S"),
			new PhonemeRule("cz", "tS"),
			new PhonemeRule("rz", "S", 'p'),
			new PhonemeRule("rz", "S", 't'),
			new PhonemeRule("rz", "S", 'k'),
			new PhonemeRule("rz", "Z"),
			new PhonemeRule("ch", "x"),
			new PhonemeRule("ci", "tS", ' ', 'V'),
			new PhonemeRule("si", "S", ' ', 'V'),
			new PhonemeRule("zi", "Z", ' ', 'V'),
			new PhonemeRule("ni", "n,j", ' ', 'V'),
			new PhonemeRule("ci", "tS,i"),
			new PhonemeRule("si", "S,i"),
			new PhonemeRule("zi", "Z,i"),
			new PhonemeRule("ni", "n,j,i"),
			new PhonemeRule("ć", "tS"),
			new PhonemeRule("ś", "S"),
			new PhonemeRule("ź", "Z"),
			new PhonemeRule("ż", "Z"),
			new PhonemeRule("ń", "n,j"),
			new PhonemeRule("ł", "w"),
			new PhonemeRule("w", "v"),
			new PhonemeRule("ą", "o,m", ' ', 'b'),
			new PhonemeRule("ą", "o,m", ' ', 'p'),
			new PhonemeRule("ą", "o,n", ' ', 'd'),
			new PhonemeRule("ą", "o,n", ' ', 't'),
			new PhonemeRule("ę", "e,m", ' ', 'b'),
			new PhonemeRule("ę", "e,m", ' ', 'p'),
			new PhonemeRule("ę", "e,n", ' ', 'd'),
			new PhonemeRule("ę", "e,n", ' ', 't'),
			new PhonemeRule("ą", "o,N"),
			new PhonemeRule("ę", "e", ' ', '#'),
			new PhonemeRule("ę", "e,N"),
			new PhonemeRule("ó", "u"),
			new PhonemeRule("c", "t,s"),
			new PhonemeRule("y", "I"),
			new PhonemeRule("i", "j", ' ', 'V'),
			new PhonemeRule("a", "A"),
			new PhonemeRule("e", "e"),
			new PhonemeRule("i", "i"),
			new PhonemeRule("o", "o"),
			new PhonemeRule("u", "u"),
			new PhonemeRule("j", "j"),
			new PhonemeRule("h", "h"),
			new PhonemeRule("x", "k,s"),
			new PhonemeRule("q", "k"),
			new PhonemeRule("v", "v"),
			new PhonemeRule("b", "b"),
			new PhonemeRule("d", "d"),
			new PhonemeRule("f", "f"),
			new PhonemeRule("g", "g"),
			new PhonemeRule("k", "k"),
			new PhonemeRule("l", "l"),
			new PhonemeRule("m", "m"),
			new PhonemeRule("n", "n"),
			new PhonemeRule("p", "p"),
			new PhonemeRule("r", "r"),
			new PhonemeRule("s", "s"),
			new PhonemeRule("t", "t"),
			new PhonemeRule("z", "z")
		};
		return languageRuleSet;
	}

	private static List<string> NumberWordsPolish(int _value)
	{
		string[] array = new string[20]
		{
			"zero", "jeden", "dwa", "trzy", "cztery", "pięć", "sześć", "siedem", "osiem", "dziewięć",
			"dziesięć", "jedenaście", "dwanaście", "trzynaście", "czternaście", "piętnaście", "szesnaście", "siedemnaście", "osiemnaście", "dziewiętnaście"
		};
		string[] array2 = new string[8] { "dwadzieścia", "trzydzieści", "czterdzieści", "pięćdziesiąt", "sześćdziesiąt", "siedemdziesiąt", "osiemdziesiąt", "dziewięćdziesiąt" };
		string[] array3 = new string[9] { "sto", "dwieście", "trzysta", "czterysta", "pięćset", "sześćset", "siedemset", "osiemset", "dziewięćset" };
		List<string> list = new List<string>();
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			int num3 = num2 % 100;
			int num4 = num2 % 10;
			string[] array4 = ((num != 1000000000) ? new string[3] { "milion", "miliony", "milionów" } : new string[3] { "miliard", "miliardy", "miliardów" });
			list.AddRange(NumberWordsPolish(num2));
			list.Add((num2 == 1) ? array4[0] : ((num4 >= 2 && num4 <= 4 && (num3 < 12 || num3 > 14)) ? array4[1] : array4[2]));
			_value %= num;
			if (_value > 0)
			{
				list.AddRange(NumberWordsPolish(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			int num5 = _value / 1000;
			int num6 = num5 % 100;
			int num7 = num5 % 10;
			if (num5 > 1)
			{
				list.AddRange(NumberWordsPolish(num5));
			}
			list.Add((num5 == 1) ? "tysiąc" : ((num7 >= 2 && num7 <= 4 && (num6 < 12 || num6 > 14)) ? "tysiące" : "tysięcy"));
			_value %= 1000;
		}
		if (_value >= 100)
		{
			list.Add(array3[_value / 100 - 1]);
			_value %= 100;
		}
		if (_value >= 20)
		{
			list.Add(array2[_value / 10 - 2]);
			_value %= 10;
		}
		if (_value > 0 || list.Count == 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static bool ContainsKana(string _word)
	{
		for (int i = 0; i < _word.Length; i++)
		{
			if (CharIsKana(_word[i]))
			{
				return true;
			}
		}
		return false;
	}

	private static bool CharIsKana(char _char)
	{
		if (_char >= 'ぁ' && _char <= 'ゖ')
		{
			return true;
		}
		if (_char >= 'ァ' && _char <= 'ヺ')
		{
			return true;
		}
		if (_char != 'ー' && _char != 'ゝ' && _char != 'ゞ' && _char != 'ヽ')
		{
			return _char == 'ヾ';
		}
		return true;
	}

	private static char KatakanaToHiragana(char _char)
	{
		if ((_char >= 'ァ' && _char <= 'ヶ') || _char == 'ヽ' || _char == 'ヾ')
		{
			return (char)(_char - 96);
		}
		return _char;
	}

	private static string ExpandKanaRepetition(string _word)
	{
		StringBuilder stringBuilder = new StringBuilder(_word.Length);
		foreach (char c2 in _word)
		{
			char c3 = KatakanaToHiragana(c2);
			if ((c3 == 'ゝ' || c3 == 'ゞ') && stringBuilder.Length > 0)
			{
				char c4 = KatakanaToHiragana(stringBuilder[stringBuilder.Length - 1]);
				if (c4 >= 'ぁ' && c4 <= 'ゖ')
				{
					string text = (c4.ToString().Normalize(NormalizationForm.FormD)[0] + ((c3 == 'ゞ') ? "\u3099" : "")).Normalize(NormalizationForm.FormC);
					if (text.Length == 1)
					{
						stringBuilder.Append(text);
						continue;
					}
				}
			}
			stringBuilder.Append(c2);
		}
		return stringBuilder.ToString();
	}

	private static string PhonemesJapanese(string _word)
	{
		if (kanaSyllables == null)
		{
			BuildJapanese();
		}
		_word = ExpandKanaRepetition(_word);
		_word = Regex.Replace(_word, "^((?:[こそあど]れ(?:ら)?|[こそど]こ|あそこ|[こそあど](?:ちら|っち)|(?:わた(?:く)?し|ぼく|おれ|きみ|あなた|かれ|かのじょ|われ)(?:たち|ら)?|みんな|みなさん|だれ))([はへ])(?!じめ|じま)", (Match _match) => _match.Groups[1].Value + ((_match.Groups[2].Value == "は") ? "わ" : "え"));
		if (_word == "は")
		{
			_word = "わ";
		}
		if (_word == "へ")
		{
			_word = "え";
		}
		HashSet<int> hashSet = null;
		if (ContainsHan(_word))
		{
			hashSet = new HashSet<int>();
			_word = ReadJapanese(_word, hashSet);
			if (_word == null)
			{
				return null;
			}
		}
		_word = _word.Replace("こんにちは", "こんにちわ").Replace("こんばんは", "こんばんわ");
		_word = Regex.Replace(_word, "(わたし|ぼく|おれ|きみ)は(?!じめ|じま)", (Match _match) => _match.Groups[1].Value + "わ");
		List<string> list = new List<string>();
		bool flag = false;
		for (int num = 0; num < _word.Length; num++)
		{
			char c2 = KatakanaToHiragana(_word[num]);
			switch (c2)
			{
			case 'っ':
				flag = true;
				continue;
			case 'ー':
			{
				string text = LastVowelCode(list);
				if (text != null)
				{
					list.Add(text);
				}
				else if (!flag && list.Count > 0 && list[list.Count - 1] == "N")
				{
					list.Add("N");
				}
				continue;
			}
			case 'ん':
				list.Add(NasalCode(NextKanaSyllable(_word, num + 1)));
				continue;
			}
			string value = null;
			int num2 = num;
			if (num + 1 < _word.Length)
			{
				string key = new string(new char[2]
				{
					c2,
					KatakanaToHiragana(_word[num + 1])
				});
				if (kanaDigraphs.TryGetValue(key, out value))
				{
					num++;
				}
			}
			if (value == null && !kanaSyllables.TryGetValue(c2, out value))
			{
				return null;
			}
			if (hashSet == null || !hashSet.Contains(num2))
			{
				if (num == num2 && c2 == 'う' && LastVowelCode(list) == "o")
				{
					value = "o";
				}
				if (num == num2 && c2 == 'い' && LastVowelCode(list) == "e")
				{
					value = "e";
				}
			}
			if (flag)
			{
				value = GeminateCode(value) + "," + value;
				flag = false;
			}
			list.Add(value);
		}
		return string.Join(",", list);
	}

	private static string NextKanaSyllable(string _word, int _index)
	{
		while (_index < _word.Length)
		{
			char c2 = KatakanaToHiragana(_word[_index]);
			if (kanaSyllables.TryGetValue(c2, out var value))
			{
				return value;
			}
			if (CharIsKana(c2))
			{
				return null;
			}
			_index++;
		}
		return null;
	}

	private static string NasalCode(string _nextSyllable)
	{
		if (_nextSyllable == null)
		{
			return "N";
		}
		string text = FirstCode(_nextSyllable);
		switch (text)
		{
		case "p":
		case "b":
		case "m":
			return "m";
		case "k":
		case "g":
			return "N";
		default:
			if (text.Length == 1 && "AIUeojw".IndexOf(text[0]) >= 0)
			{
				return "N";
			}
			return "n";
		}
	}

	private static string FirstCode(string _syllable)
	{
		int num = _syllable.IndexOf(',');
		if (num < 0)
		{
			return _syllable;
		}
		return _syllable.Substring(0, num);
	}

	private static string GeminateCode(string _syllable)
	{
		string text = FirstCode(_syllable);
		if (text == "tS")
		{
			return "t";
		}
		if (text == "dZ")
		{
			return "d";
		}
		return text;
	}

	private static string LastVowelCode(List<string> _chunks)
	{
		if (_chunks.Count == 0)
		{
			return null;
		}
		string text = _chunks[_chunks.Count - 1];
		int num = text.LastIndexOf(',');
		string text2 = ((num < 0) ? text : text.Substring(num + 1));
		if ("AIUeoiu".Contains(text2))
		{
			return text2;
		}
		return null;
	}

	private static void BuildJapanese()
	{
		kanaSyllables = new Dictionary<char, string>
		{
			{ 'あ', "A" },
			{ 'い', "I" },
			{ 'う', "U" },
			{ 'え', "e" },
			{ 'お', "o" },
			{ 'ぁ', "A" },
			{ 'ぃ', "I" },
			{ 'ぅ', "U" },
			{ 'ぇ', "e" },
			{ 'ぉ', "o" },
			{ 'か', "k,A" },
			{ 'き', "k,I" },
			{ 'く', "k,U" },
			{ 'け', "k,e" },
			{ 'こ', "k,o" },
			{ 'が', "g,A" },
			{ 'ぎ', "g,I" },
			{ 'ぐ', "g,U" },
			{ 'げ', "g,e" },
			{ 'ご', "g,o" },
			{ 'さ', "s,A" },
			{ 'し', "S,I" },
			{ 'す', "s,U" },
			{ 'せ', "s,e" },
			{ 'そ', "s,o" },
			{ 'ざ', "z,A" },
			{ 'じ', "dZ,I" },
			{ 'ず', "z,U" },
			{ 'ぜ', "z,e" },
			{ 'ぞ', "z,o" },
			{ 'た', "t,A" },
			{ 'ち', "tS,I" },
			{ 'つ', "t,s,U" },
			{ 'て', "t,e" },
			{ 'と', "t,o" },
			{ 'だ', "d,A" },
			{ 'ぢ', "dZ,I" },
			{ 'づ', "z,U" },
			{ 'で', "d,e" },
			{ 'ど', "d,o" },
			{ 'な', "n,A" },
			{ 'に', "n,I" },
			{ 'ぬ', "n,U" },
			{ 'ね', "n,e" },
			{ 'の', "n,o" },
			{ 'は', "h,A" },
			{ 'ひ', "h,I" },
			{ 'ふ', "f,U" },
			{ 'へ', "h,e" },
			{ 'ほ', "h,o" },
			{ 'ば', "b,A" },
			{ 'び', "b,I" },
			{ 'ぶ', "b,U" },
			{ 'べ', "b,e" },
			{ 'ぼ', "b,o" },
			{ 'ぱ', "p,A" },
			{ 'ぴ', "p,I" },
			{ 'ぷ', "p,U" },
			{ 'ぺ', "p,e" },
			{ 'ぽ', "p,o" },
			{ 'ま', "m,A" },
			{ 'み', "m,I" },
			{ 'む', "m,U" },
			{ 'め', "m,e" },
			{ 'も', "m,o" },
			{ 'や', "j,A" },
			{ 'ゆ', "j,U" },
			{ 'よ', "j,o" },
			{ 'ゃ', "j,A" },
			{ 'ゅ', "j,U" },
			{ 'ょ', "j,o" },
			{ 'ら', "r,A" },
			{ 'り', "r,I" },
			{ 'る', "r,U" },
			{ 'れ', "r,e" },
			{ 'ろ', "r,o" },
			{ 'わ', "w,A" },
			{ 'ゎ', "w,A" },
			{ 'を', "o" },
			{ 'ゐ', "I" },
			{ 'ゑ', "e" },
			{ 'ゔ', "v,U" },
			{ 'ヷ', "v,A" },
			{ 'ヸ', "v,I" },
			{ 'ヹ', "v,e" },
			{ 'ヺ', "v,o" }
		};
		kanaDigraphs = new Dictionary<string, string>
		{
			{ "きゃ", "k,j,A" },
			{ "きゅ", "k,j,U" },
			{ "きょ", "k,j,o" },
			{ "ぎゃ", "g,j,A" },
			{ "ぎゅ", "g,j,U" },
			{ "ぎょ", "g,j,o" },
			{ "しゃ", "S,A" },
			{ "しゅ", "S,U" },
			{ "しょ", "S,o" },
			{ "じゃ", "dZ,A" },
			{ "じゅ", "dZ,U" },
			{ "じょ", "dZ,o" },
			{ "ちゃ", "tS,A" },
			{ "ちゅ", "tS,U" },
			{ "ちょ", "tS,o" },
			{ "ぢゃ", "dZ,A" },
			{ "ぢゅ", "dZ,U" },
			{ "ぢょ", "dZ,o" },
			{ "にゃ", "n,j,A" },
			{ "にゅ", "n,j,U" },
			{ "にょ", "n,j,o" },
			{ "ひゃ", "h,j,A" },
			{ "ひゅ", "h,j,U" },
			{ "ひょ", "h,j,o" },
			{ "びゃ", "b,j,A" },
			{ "びゅ", "b,j,U" },
			{ "びょ", "b,j,o" },
			{ "ぴゃ", "p,j,A" },
			{ "ぴゅ", "p,j,U" },
			{ "ぴょ", "p,j,o" },
			{ "みゃ", "m,j,A" },
			{ "みゅ", "m,j,U" },
			{ "みょ", "m,j,o" },
			{ "りゃ", "r,j,A" },
			{ "りゅ", "r,j,U" },
			{ "りょ", "r,j,o" },
			{ "ふぁ", "f,A" },
			{ "ふぃ", "f,I" },
			{ "ふぇ", "f,e" },
			{ "ふぉ", "f,o" },
			{ "てぃ", "t,I" },
			{ "でぃ", "d,I" },
			{ "とぅ", "t,U" },
			{ "どぅ", "d,U" },
			{ "うぃ", "w,I" },
			{ "うぇ", "w,e" },
			{ "うぉ", "w,o" },
			{ "しぇ", "S,e" },
			{ "ちぇ", "tS,e" },
			{ "じぇ", "dZ,e" },
			{ "ゔぁ", "v,A" },
			{ "ゔぃ", "v,I" },
			{ "ゔぇ", "v,e" },
			{ "ゔぉ", "v,o" },
			{ "つぁ", "t,s,A" },
			{ "つぃ", "t,s,I" },
			{ "つぇ", "t,s,e" },
			{ "つぉ", "t,s,o" },
			{ "いぇ", "j,e" },
			{ "てゅ", "t,j,U" },
			{ "でゅ", "d,j,U" },
			{ "ふゅ", "f,j,U" },
			{ "ゔゅ", "v,j,U" },
			{ "くぁ", "k,w,A" },
			{ "くぃ", "k,w,I" },
			{ "くぇ", "k,w,e" },
			{ "くぉ", "k,w,o" },
			{ "ぐぁ", "g,w,A" }
		};
	}

	private static LanguageRuleSet BuildJapaneseNumbers()
	{
		return new LanguageRuleSet
		{
			vowels = "",
			frontVowels = "",
			numberWords = NumberWordsJapanese,
			wordExceptions = new Dictionary<string, string>(),
			rules = new PhonemeRule[0]
		};
	}

	private static List<string> NumberWordsJapanese(int _value)
	{
		return new List<string> { NumberCompoundJapanese(_value) };
	}

	private static string NumberCompoundJapanese(int _value)
	{
		string[] array = new string[10] { "ぜろ", "いち", "に", "さん", "よん", "ご", "ろく", "なな", "はち", "きゅう" };
		if (_value == 0)
		{
			return array[0];
		}
		StringBuilder stringBuilder = new StringBuilder();
		if (_value >= 100000000)
		{
			stringBuilder.Append(NumberCompoundJapanese(_value / 100000000));
			stringBuilder.Append("おく");
			_value %= 100000000;
		}
		if (_value >= 10000)
		{
			stringBuilder.Append(NumberCompoundJapanese(_value / 10000));
			stringBuilder.Append("まん");
			_value %= 10000;
		}
		if (_value >= 1000)
		{
			int num = _value / 1000;
			if (num == 3)
			{
				stringBuilder.Append("さんぜん");
			}
			else if (num == 8)
			{
				stringBuilder.Append("はっせん");
			}
			else
			{
				if (num > 1)
				{
					stringBuilder.Append(NumberCompoundJapanese(num));
				}
				stringBuilder.Append("せん");
			}
			_value %= 1000;
		}
		if (_value >= 100)
		{
			int num2 = _value / 100;
			if (num2 == 3)
			{
				stringBuilder.Append("さんびゃく");
			}
			else if (num2 == 6)
			{
				stringBuilder.Append("ろっぴゃく");
			}
			else if (num2 == 8)
			{
				stringBuilder.Append("はっぴゃく");
			}
			else
			{
				if (num2 > 1)
				{
					stringBuilder.Append(array[num2]);
				}
				stringBuilder.Append("ひゃく");
			}
			_value %= 100;
		}
		if (_value >= 10)
		{
			if (_value / 10 > 1)
			{
				stringBuilder.Append(array[_value / 10]);
			}
			stringBuilder.Append("じゅう");
			_value %= 10;
		}
		if (_value > 0)
		{
			stringBuilder.Append(array[_value]);
		}
		return stringBuilder.ToString();
	}

	private static bool ContainsHangul(string _word)
	{
		foreach (char c2 in _word)
		{
			if ((c2 >= '가' && c2 <= '힣') || (c2 >= 'ᄀ' && c2 <= 'ᇿ'))
			{
				return true;
			}
		}
		return false;
	}

	private static string PhonemesKorean(string _word)
	{
		if (_word.IndexOf('ᄏ') >= 0 || _word.IndexOf('ᄒ') >= 0)
		{
			_word = _word.Replace("ᄏ", "크").Replace("ᄒ", "흐");
		}
		string[] array = new string[19]
		{
			"기역", "쌍기역", "니은", "디귿", "쌍디귿", "리을", "미음", "비읍", "쌍비읍", "시옷",
			"쌍시옷", "이응", "지읒", "쌍지읒", "치읓", "키읔", "티읕", "피읖", "히읗"
		};
		string[] array2 = new string[27]
		{
			"ᄀ", "ᄁ", "ᄀᄉ", "ᄂ", "ᄂᄌ", "ᄂᄒ", "ᄃ", "ᄅ", "ᄅᄀ", "ᄅᄆ",
			"ᄅᄇ", "ᄅᄉ", "ᄅᄐ", "ᄅᄑ", "ᄅᄒ", "ᄆ", "ᄇ", "ᄇᄉ", "ᄉ", "ᄊ",
			"ᄋ", "ᄌ", "ᄎ", "ᄏ", "ᄐ", "ᄑ", "ᄒ"
		};
		string[] array3 = new string[21]
		{
			"아", "애", "야", "얘", "어", "에", "여", "예", "오", "와",
			"왜", "외", "요", "우", "워", "웨", "위", "유", "으", "의",
			"이"
		};
		StringBuilder stringBuilder = new StringBuilder();
		string text = _word;
		foreach (char c2 in text)
		{
			if (c2 >= 'ᄀ' && c2 <= 'ᄒ')
			{
				stringBuilder.Append(array[c2 - 4352]);
			}
			else if (c2 >= 'ᅡ' && c2 <= 'ᅵ')
			{
				stringBuilder.Append(array3[c2 - 4449]);
			}
			else if ((c2 >= 'ᆨ' && c2 <= 'ᇂ') || c2 == 'ᄚ' || c2 == 'ᄡ')
			{
				string text2 = array2[c2 switch
				{
					'ᄡ' => 17, 
					'ᄚ' => 14, 
					_ => c2 - 4520, 
				}];
				foreach (char c3 in text2)
				{
					stringBuilder.Append(array[c3 - 4352]);
				}
			}
			else
			{
				stringBuilder.Append(c2);
			}
		}
		_word = stringBuilder.ToString();
		string[] array4 = new string[19]
		{
			"g", "k,k", "n", "d", "t,t", "r", "m", "b", "p,p", "s",
			"s,s", "", "dZ", "t,tS", "tS", "k", "t", "p", "h"
		};
		string[] array5 = new string[21]
		{
			"A", "e", "j,A", "j,e", "V", "e", "j,V", "j,e", "o", "w,A",
			"w,e", "w,e", "j,o", "u", "w,V", "w,e", "w,i", "j,u", "U", "U,i",
			"i"
		};
		string[] array6 = new string[28]
		{
			"", "k", "k", "k", "n", "n", "n", "t", "l", "k",
			"m", "l", "l", "l", "p", "l", "m", "p", "p", "t",
			"t", "N", "t", "t", "k", "t", "p", "t"
		};
		string[] array7 = new string[28]
		{
			"", "g", "k,k", "s,s", "n", "dZ", "n", "d", "r", "g",
			"m", "b", "s,s", "t", "p", "r", "m", "b", "s,s", "s",
			"s,s", "N", "dZ", "tS", "k", "t", "p", ""
		};
		string[] array8 = new string[28]
		{
			"", "", "", "k", "", "n", "", "", "", "l",
			"l", "l", "l", "l", "l", "", "", "", "p", "",
			"", "", "", "", "", "", "", ""
		};
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		List<int> list4 = new List<int>();
		List<int> list5 = new List<int>();
		text = _word;
		foreach (char c4 in text)
		{
			if (c4 < '가' || c4 > '힣')
			{
				return null;
			}
			int num = c4 - 44032;
			int num2 = num / 588;
			int num3 = num % 588 / 28;
			if (num3 == 19 && num2 != 11)
			{
				num3 = 20;
			}
			string item = array4[num2];
			list.Add(item);
			list2.Add(array5[num3]);
			list3.Add(array6[num % 28]);
			list4.Add(num % 28);
			list5.Add(num3);
		}
		foreach (KeyValuePair<string, int> koreanCompoundBoundary in koreanCompoundBoundaries)
		{
			if (_word.StartsWith(koreanCompoundBoundary.Key, StringComparison.Ordinal))
			{
				int value = koreanCompoundBoundary.Value;
				int num4 = list5[value];
				if (list[value].Length == 0 && (num4 == 2 || num4 == 6 || num4 == 12 || num4 == 17 || num4 == 20))
				{
					list[value] = ((list3[value - 1] == "l") ? "l" : "n");
				}
				break;
			}
		}
		for (int k = 0; k + 1 < list.Count; k++)
		{
			int num5 = list4[k];
			string text3 = list[k + 1];
			if (text3.Length == 0 && num5 != 21)
			{
				list[k + 1] = array7[num5];
				list3[k] = array8[num5];
				if (list5[k + 1] == 20)
				{
					if (num5 == 7)
					{
						list[k + 1] = "dZ";
					}
					if (num5 == 25 || num5 == 13)
					{
						list[k + 1] = "tS";
					}
				}
				continue;
			}
			if (num5 == 27 || num5 == 6 || num5 == 15)
			{
				switch (text3)
				{
				case "g":
				case "d":
				case "dZ":
				case "s":
					list[k + 1] = text3 switch
					{
						"s" => "s,s", 
						"d" => "t", 
						"g" => "k", 
						_ => "tS", 
					};
					list3[k] = num5 switch
					{
						15 => "l", 
						6 => "n", 
						_ => "", 
					};
					break;
				}
			}
			if (text3 == "h" && list5[k + 1] == 20 && (num5 == 5 || num5 == 9 || num5 == 11))
			{
				list[k + 1] = num5 switch
				{
					9 => "k", 
					5 => "tS", 
					_ => "p", 
				};
				list3[k] = ((num5 == 5) ? "n" : "l");
			}
			else if (text3 == "h" && (list3[k] == "k" || list3[k] == "t" || list3[k] == "p"))
			{
				list[k + 1] = ((num5 == 22 || ((num5 == 7 || num5 == 25) && list5[k + 1] == 20)) ? "tS" : list3[k]);
				list3[k] = "";
			}
			if (text3 == "r" && (list3[k] == "n" || list3[k] == "l"))
			{
				list3[k] = "l";
				list[k + 1] = "l";
			}
			else if (list3[k] == "l" && text3 == "n")
			{
				list[k + 1] = "l";
			}
			else if (text3 == "r" && list3[k].Length > 0)
			{
				list[k + 1] = "n";
			}
			text3 = list[k + 1];
			if (list3[k] == "k" || list3[k] == "t" || list3[k] == "p")
			{
				switch (text3)
				{
				case "g":
					list[k + 1] = "k,k";
					break;
				case "d":
					list[k + 1] = "t,t";
					break;
				case "b":
					list[k + 1] = "p,p";
					break;
				case "s":
					list[k + 1] = "s,s";
					break;
				case "dZ":
					list[k + 1] = "t,tS";
					break;
				}
			}
			if (text3 == "n" || text3 == "m")
			{
				if (list3[k] == "p")
				{
					list3[k] = "m";
				}
				if (list3[k] == "t")
				{
					list3[k] = "n";
				}
				if (list3[k] == "k")
				{
					list3[k] = "N";
				}
			}
		}
		List<string> list6 = new List<string>();
		for (int l = 0; l < list.Count; l++)
		{
			string text4 = list[l];
			int num6 = list5[l];
			if ((text4 == "s" || text4 == "s,s") && (num6 == 2 || num6 == 3 || num6 == 6 || num6 == 7 || num6 == 12 || num6 == 17 || num6 == 20))
			{
				text4 = ((text4 == "s") ? "S" : "S,S");
			}
			if (text4.Length > 0)
			{
				list6.Add(text4);
			}
			list6.Add(list2[l]);
			if (list3[l].Length > 0)
			{
				list6.Add(list3[l]);
			}
		}
		return string.Join(",", list6);
	}

	private static LanguageRuleSet BuildKoreanNumbers()
	{
		return new LanguageRuleSet
		{
			vowels = "",
			frontVowels = "",
			numberWords = NumberWordsKorean,
			wordExceptions = new Dictionary<string, string>(),
			rules = new PhonemeRule[0]
		};
	}

	private static List<string> NumberWordsKorean(int _value)
	{
		string[] array = new string[10] { "영", "일", "이", "삼", "사", "오", "육", "칠", "팔", "구" };
		if (_value == 0)
		{
			return new List<string> { array[0] };
		}
		StringBuilder stringBuilder = new StringBuilder();
		if (_value >= 100000000)
		{
			stringBuilder.Append(NumberWordsKorean(_value / 100000000)[0]);
			stringBuilder.Append("억");
			_value %= 100000000;
		}
		if (_value >= 10000)
		{
			if (_value / 10000 > 1)
			{
				stringBuilder.Append(NumberWordsKorean(_value / 10000)[0]);
			}
			stringBuilder.Append('만');
			_value %= 10000;
		}
		if (_value >= 1000)
		{
			if (_value / 1000 > 1)
			{
				stringBuilder.Append(array[_value / 1000]);
			}
			stringBuilder.Append('천');
			_value %= 1000;
		}
		if (_value >= 100)
		{
			if (_value / 100 > 1)
			{
				stringBuilder.Append(array[_value / 100]);
			}
			stringBuilder.Append('백');
			_value %= 100;
		}
		if (_value >= 10)
		{
			if (_value / 10 > 1)
			{
				stringBuilder.Append(array[_value / 10]);
			}
			stringBuilder.Append('십');
			_value %= 10;
		}
		if (_value > 0)
		{
			stringBuilder.Append(array[_value]);
		}
		return new List<string> { stringBuilder.ToString() };
	}

	private static Dictionary<string, string> JapaneseReadingTable(string _data)
	{
		Dictionary<string, string> dictionary = ReadingTable(_data);
		JapaneseVerbReadingsAdd(dictionary, "食べる=たべる|寝る=ねる|起きる=おきる|教える=おしえる|覚える=おぼえる|忘れる=わすれる|受ける=うける|始める=はじめる|考える=かんがえる|見せる=みせる|調べる=しらべる|答える=こたえる|集める=あつめる|助ける=たすける", _ichidan: true);
		JapaneseVerbReadingsAdd(dictionary, "飲む=のむ|読む=よむ|書く=かく|遊ぶ=あそぶ|泳ぐ=およぐ|立つ=たつ|座る=すわる|眠る=ねむる|探す=さがす|選ぶ=えらぶ|作る=つくる|洗う=あらう|笑う=わらう|泣く=なく|送る=おくる|終わる=おわる|触る=さわる|出す=だす|消す=けす|切る=きる|待つ=まつ|持つ=もつ|押す=おす|引く=ひく|使う=つかう|戻る=もどる|帰る=かえる|売る=うる|買う=かう|走る=はしる|運ぶ=はこぶ|話す=はなす", _ichidan: false);
		foreach (KeyValuePair<string, string> item in ReadingTable("高い=たかい|安い=やすい|大きい=おおきい|小さい=ちいさい|長い=ながい|短い=みじかい|重い=おもい|軽い=かるい|強い=つよい|弱い=よわい|早い=はやい|速い=はやい|遅い=おそい|近い=ちかい|遠い=とおい|暑い=あつい|寒い=さむい|熱い=あつい|冷たい=つめたい|新しい=あたらしい|古い=ふるい|明るい=あかるい|暗い=くらい|楽しい=たのしい|難しい=むずかしい|優しい=やさしい|忙しい=いそがしい|広い=ひろい|狭い=せまい|良い=よい|悪い=わるい|白い=しろい|黒い=くろい|赤い=あかい|青い=あおい"))
		{
			string text = item.Key.Substring(0, item.Key.Length - 1);
			string text2 = item.Value.Substring(0, item.Value.Length - 1);
			string[] array = new string[7] { "い", "く", "かった", "ければ", "さ", "すぎ", "そう" };
			foreach (string text3 in array)
			{
				string key = text + text3;
				if (!dictionary.ContainsKey(key))
				{
					dictionary.Add(key, text2 + text3);
				}
			}
		}
		return dictionary;
	}

	private static void JapaneseVerbReadingsAdd(Dictionary<string, string> _readings, string _data, bool _ichidan)
	{
		string[] array = new string[9] { "うわいうえおっ", "くかきくけこい", "ぐがぎぐげごい", "すさしすせそし", "つたちつてとっ", "ぬなにぬねのん", "ぶばびぶべぼん", "むまみむめもん", "るらりるれろっ" };
		foreach (KeyValuePair<string, string> item in ReadingTable(_data))
		{
			string text = item.Key.Substring(0, item.Key.Length - 1);
			string text2 = item.Value.Substring(0, item.Value.Length - 1);
			if (_ichidan)
			{
				if (!_readings.ContainsKey(text))
				{
					_readings.Add(text, text2);
				}
				japaneseVerbContinuativeStems.Add(text);
				continue;
			}
			string[] array2 = array;
			foreach (string text3 in array2)
			{
				if (text3[0] != item.Key[item.Key.Length - 1])
				{
					continue;
				}
				japaneseVerbContinuativeStems.Add(text + text3[2]);
				string text4 = text3;
				for (int j = 0; j < text4.Length; j++)
				{
					char c2 = text4[j];
					string key = text + c2;
					if (!_readings.ContainsKey(key))
					{
						_readings.Add(key, text2 + c2);
					}
				}
				break;
			}
		}
	}

	private static Dictionary<string, string> ReadingTable(string _data, bool _addCharacterReadings = false)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		string[] array = _data.Split('|');
		foreach (string text in array)
		{
			int num = text.IndexOf('=');
			if (num > 0)
			{
				dictionary[text.Substring(0, num)] = text.Substring(num + 1);
			}
		}
		if (_addCharacterReadings)
		{
			Dictionary<string, HashSet<string>> dictionary2 = new Dictionary<string, HashSet<string>>();
			foreach (KeyValuePair<string, string> item in dictionary)
			{
				string[] array2 = item.Value.Split(new char[1] { ';' }, StringSplitOptions.RemoveEmptyEntries);
				if (item.Key.Length != array2.Length)
				{
					continue;
				}
				for (int j = 0; j < item.Key.Length; j++)
				{
					string key = item.Key[j].ToString();
					if (dictionary.ContainsKey(key) || SpokenWordCharClass(item.Key[j]) != 'K')
					{
						continue;
					}
					string text2 = array2[j];
					if (text2.Length < 3 || text2[text2.Length - 2] != '^')
					{
						continue;
					}
					char c2 = text2[text2.Length - 1];
					if (c2 >= '1' && c2 <= '4')
					{
						if (!dictionary2.TryGetValue(key, out var value))
						{
							value = new HashSet<string>();
							dictionary2.Add(key, value);
						}
						value.Add(text2 + ";");
					}
				}
			}
			foreach (KeyValuePair<string, HashSet<string>> item2 in dictionary2)
			{
				if (item2.Value.Count != 1)
				{
					continue;
				}
				foreach (string item3 in item2.Value)
				{
					dictionary.Add(item2.Key, item3);
				}
			}
		}
		return dictionary;
	}

	public static int HanCharacterLength(string _text, int _index)
	{
		if (string.IsNullOrEmpty(_text) || _index < 0 || _index >= _text.Length)
		{
			return 0;
		}
		if (SpokenWordCharClass(_text[_index]) == 'K')
		{
			return 1;
		}
		if (!char.IsSurrogatePair(_text, _index))
		{
			return 0;
		}
		int num = char.ConvertToUtf32(_text, _index);
		if ((num < 131072 || num > 173791) && (num < 173824 || num > 192095) && (num < 194560 || num > 195103) && (num < 196608 || num > 210047))
		{
			return 0;
		}
		return 2;
	}

	private static bool ContainsHan(string _text)
	{
		for (int i = 0; i < _text.Length; i++)
		{
			if (HanCharacterLength(_text, i) > 0)
			{
				return true;
			}
		}
		return false;
	}

	internal static string JapaneseCounterReading(int _value, string _counter)
	{
		if (_counter == "人" && _value == 1)
		{
			return "ひとり";
		}
		if (_counter == "人" && _value == 2)
		{
			return "ふたり";
		}
		if (_counter == "歳" || _counter == "才")
		{
			if (_value == 20)
			{
				return "はたち";
			}
			_counter = "歳";
		}
		string[] array = new string[11]
		{
			"", "いちにち", "ふつか", "みっか", "よっか", "いつか", "むいか", "なのか", "ようか", "ここのか",
			"とおか"
		};
		string[] array2 = new string[11]
		{
			"", "ひとつ", "ふたつ", "みっつ", "よっつ", "いつつ", "むっつ", "ななつ", "やっつ", "ここのつ",
			"とお"
		};
		if (_counter == "つ" && _value >= 1 && _value <= 10)
		{
			return array2[_value];
		}
		if (_counter == "日" && _value >= 1 && _value <= 10)
		{
			return array[_value];
		}
		if (_counter == "日" && (_value == 14 || _value == 20 || _value == 24))
		{
			return _value switch
			{
				20 => "はつか", 
				14 => "じゅうよっか", 
				_ => "にじゅうよっか", 
			};
		}
		string text = new Dictionary<string, string>
		{
			{ "人", "にん" },
			{ "枚", "まい" },
			{ "個", "こ" },
			{ "本", "ほん" },
			{ "分", "ふん" },
			{ "匹", "ひき" },
			{ "杯", "はい" },
			{ "回", "かい" },
			{ "階", "かい" },
			{ "冊", "さつ" },
			{ "歳", "さい" },
			{ "台", "だい" },
			{ "つ", "つ" },
			{ "時", "じ" },
			{ "秒", "びょう" },
			{ "年", "ねん" },
			{ "月", "がつ" },
			{ "日", "にち" },
			{ "か月", "かげつ" },
			{ "ヶ月", "かげつ" }
		}[_counter];
		string text2 = NumberWordsForSpeech(_value, "ja");
		int num = _value % 10;
		if ((_counter == "時" && (num == 4 || num == 7 || num == 9)) || (_counter == "月" && (_value == 4 || _value == 7 || _value == 9)))
		{
			text2 = ((_value >= 10) ? NumberWordsForSpeech(_value - num, "ja") : "") + num switch
			{
				7 => "しち", 
				4 => (_counter == "月") ? "し" : "よ", 
				_ => "く", 
			};
		}
		if (_counter == "人" && num == 4)
		{
			text2 = text2.Substring(0, text2.Length - 2) + "よ";
		}
		switch (_counter)
		{
		case "本":
		case "分":
		case "個":
		case "匹":
		case "杯":
		case "回":
		case "階":
		case "冊":
		case "歳":
		case "か月":
		case "ヶ月":
			if (num == 1)
			{
				text2 = text2.Substring(0, text2.Length - 2) + "いっ";
			}
			if (num == 6 && _counter != "冊" && _counter != "歳")
			{
				text2 = text2.Substring(0, text2.Length - 2) + "ろっ";
			}
			if (num == 8)
			{
				text2 = text2.Substring(0, text2.Length - 2) + "はっ";
			}
			if (num == 0 && _value > 0 && text2.EndsWith("じゅう", StringComparison.Ordinal))
			{
				text2 = text2.Substring(0, text2.Length - 3) + "じゅっ";
			}
			switch (_counter)
			{
			case "本":
			case "匹":
			case "杯":
			{
				string text3 = ((_counter == "本") ? "ぽん" : ((_counter == "匹") ? "ぴき" : "ぱい"));
				string text4 = ((_counter == "本") ? "ぼん" : ((_counter == "匹") ? "びき" : "ばい"));
				text = ((num == 3) ? text4 : ((num == 1 || num == 6 || num == 8 || (num == 0 && _value > 0)) ? text3 : text));
				if (text2.EndsWith("せん", StringComparison.Ordinal) || text2.EndsWith("ぜん", StringComparison.Ordinal) || text2.EndsWith("まん", StringComparison.Ordinal))
				{
					text = text4;
				}
				break;
			}
			}
			if (_counter == "分")
			{
				text = ((num == 1 || num == 3 || num == 4 || num == 6 || num == 8 || (num == 0 && _value > 0)) ? "ぷん" : "ふん");
			}
			if (_counter == "階" && num == 3)
			{
				text = "がい";
			}
			if (_counter != "冊" && _counter != "歳" && text2.EndsWith("ひゃく", StringComparison.Ordinal))
			{
				text2 = text2.Substring(0, text2.Length - 3) + "ひゃっ";
			}
			if (_counter != "冊" && _counter != "歳" && text2.EndsWith("びゃく", StringComparison.Ordinal))
			{
				text2 = text2.Substring(0, text2.Length - 3) + "びゃっ";
			}
			if (_counter != "冊" && _counter != "歳" && text2.EndsWith("ぴゃく", StringComparison.Ordinal))
			{
				text2 = text2.Substring(0, text2.Length - 3) + "ぴゃっ";
			}
			break;
		}
		return text2 + text;
	}

	private static bool TryJapaneseCounterReading(string _text, int _index, out string _reading, out int _length)
	{
		_reading = null;
		_length = 0;
		if (_index > 0 && "0123456789零〇一二三四五六七八九十百千万億".IndexOf(_text[_index - 1]) >= 0)
		{
			return false;
		}
		int i;
		for (i = _index; i < _text.Length && i - _index < 16 && "0123456789零〇一二三四五六七八九十百千万億".IndexOf(_text[i]) >= 0; i++)
		{
		}
		if (i == _index || i == _text.Length)
		{
			return false;
		}
		string text = _text[i].ToString();
		if (i + 1 < _text.Length && (text == "か" || text == "ヶ") && _text[i + 1] == '月')
		{
			text += "月";
		}
		else if ("人本枚個匹回冊歳才杯台階つ時分秒年月日".IndexOf(_text[i]) < 0)
		{
			return false;
		}
		int num = i + text.Length;
		bool flag = num < _text.Length && _text[num] == '間' && ("時分秒年月日".IndexOf(_text[i]) >= 0 || text == "か月" || text == "ヶ月");
		if (text == "分" && !flag)
		{
			return false;
		}
		if (!TryJapaneseInteger(_text.Substring(_index, i - _index), out var _value))
		{
			return false;
		}
		_reading = JapaneseCounterReading(_value, text) + (flag ? "かん" : "");
		_length = num - _index + (flag ? 1 : 0);
		return true;
	}

	private static bool TryJapaneseInteger(string _text, out int _value)
	{
		_value = 0;
		long num = 0L;
		long num2 = 0L;
		long num3 = -1L;
		int num4 = 10000;
		int num5 = int.MaxValue;
		foreach (char c2 in _text)
		{
			int num6 = "〇一二三四五六七八九".IndexOf(c2);
			if (c2 == '零')
			{
				num6 = 0;
			}
			if (c2 >= '0' && c2 <= '9')
			{
				num6 = c2 - 48;
			}
			if (num6 >= 0)
			{
				num3 = Math.Max(0L, num3) * 10 + num6;
				if (num3 > int.MaxValue)
				{
					return false;
				}
				continue;
			}
			int num7 = c2 switch
			{
				'億' => 100000000, 
				'万' => 10000, 
				'千' => 1000, 
				'百' => 100, 
				'十' => 10, 
				_ => 0, 
			};
			if (num7 == 0 || num3 == 0L)
			{
				return false;
			}
			if (num7 < 10000)
			{
				if (num7 >= num4)
				{
					return false;
				}
				num2 += Math.Max(1L, num3) * num7;
				num4 = num7;
			}
			else
			{
				if (num7 >= num5)
				{
					return false;
				}
				num += Math.Max(1L, num2 + Math.Max(0L, num3)) * num7;
				num2 = 0L;
				num4 = 10000;
				num5 = num7;
			}
			num3 = -1L;
			if (num + num2 > int.MaxValue)
			{
				return false;
			}
		}
		num += num2 + Math.Max(0L, num3);
		if (num > int.MaxValue)
		{
			return false;
		}
		_value = (int)num;
		return true;
	}

	private static bool TryJapaneseWordReading(string _text, int _index, out string _reading, out int _length)
	{
		_reading = null;
		_length = Math.Min(16, _text.Length - _index);
		while (_length > 0 && !japaneseReadings.TryGetValue(_text.Substring(_index, _length), out _reading))
		{
			_length--;
		}
		if (TTSJapaneseWords.TryGetReading(_text, _index, out var reading, out var length) && (length > _length || (length == _length && JapaneseContinuativeReading(_text, _index, _length))))
		{
			_reading = reading;
			_length = length;
		}
		if (_length <= HanCharacterLength(_text, _index) && TryJapaneseCharacterReading(_text, _index, out var _reading2, out var _length2) && _length2 > _length)
		{
			_reading = _reading2;
			_length = _length2;
		}
		return _length > 0;
	}

	private static bool JapaneseContinuativeReading(string _text, int _index, int _length)
	{
		if (japaneseVerbContinuativeStems.Contains(_text.Substring(_index, _length)) || !TTSJapaneseWords.IsContinuativeStem(_text, _index, _length))
		{
			return false;
		}
		int num = _index + _length;
		string[] array = new string[11]
		{
			"ます", "ました", "ません", "ましょう", "たい", "たかった", "たく", "ながら", "つつ", "て",
			"た"
		};
		foreach (string text in array)
		{
			if (num + text.Length <= _text.Length && string.CompareOrdinal(_text, num, text, 0, text.Length) == 0 && JapaneseInflectionBoundary(_text, num + text.Length, text))
			{
				return true;
			}
		}
		return false;
	}

	private static bool TryReadKnownWords(string _text, Dictionary<string, string> _readings, bool _allowKana, out string _reading, HashSet<int> _wordStarts = null, bool _traditional = false)
	{
		StringBuilder stringBuilder = new StringBuilder();
		int num = 0;
		while (num < _text.Length)
		{
			int _length = 0;
			string _reading2 = null;
			if (_allowKana)
			{
				TryJapaneseWordReading(_text, num, out _reading2, out _length);
			}
			else
			{
				_length = Math.Min(16, _text.Length - num);
				while (_length > 0 && !_readings.TryGetValue(_text.Substring(num, _length), out _reading2))
				{
					_length--;
				}
			}
			if (_allowKana && TryJapaneseCounterReading(_text, num, out var _reading3, out var _length2) && _length2 >= _length)
			{
				_reading2 = _reading3;
				_length = _length2;
			}
			if (_length == 0)
			{
				if (_allowKana)
				{
					TryJapaneseCharacterReading(_text, num, out _reading2, out _length);
				}
				else if (_readings == chineseReadings)
				{
					TryChineseCharacterReading(_text, num, _traditional, out _reading2, out _length);
				}
			}
			if (_length > 0)
			{
				if (_wordStarts != null)
				{
					_wordStarts.Add(_allowKana ? stringBuilder.Length : num);
					if (_allowKana && (TTSJapaneseWords.IsPredicate(_text, num, _length) || (HanCharacterLength(_text, num) > 0 && _length == HanCharacterLength(_text, num) + 1)) && _text[num + _length - 1] == 'う' && _reading2.EndsWith("う", StringComparison.Ordinal))
					{
						_wordStarts.Add(stringBuilder.Length + _reading2.Length - 1);
					}
				}
				stringBuilder.Append(_reading2);
				num += _length;
				if (_readings == thaiReadings && num < _text.Length && _text[num] == 'ๆ')
				{
					stringBuilder.Append(_reading2);
					num++;
				}
				if (_allowKana && num < _text.Length && (_text[num] == 'は' || _text[num] == 'へ') && !JapanesePredicateReading(_text, num - _length, _length) && !JapaneseVerbContinuation(_text, num, _length))
				{
					stringBuilder.Append((_text[num] == 'は') ? 'わ' : 'え');
					num++;
				}
			}
			else
			{
				if (!_allowKana || !CharIsKana(_text[num]))
				{
					_reading = null;
					return false;
				}
				char c2 = _text[num];
				if (num == 0 && num + 1 < _text.Length && HanCharacterLength(_text, num + 1) > 0 && (c2 == 'は' || c2 == 'へ'))
				{
					c2 = ((c2 == 'は') ? 'わ' : 'え');
				}
				stringBuilder.Append(c2);
				num++;
			}
		}
		_reading = stringBuilder.ToString();
		return stringBuilder.Length > 0;
	}

	private static bool JapanesePredicateReading(string _text, int _index, int _length)
	{
		if (TTSJapaneseWords.IsPredicate(_text, _index, _length))
		{
			return true;
		}
		char c2 = _text[_index + _length - 1];
		if (c2 == 'た' || c2 == 'だ')
		{
			return ContainsHan(_text.Substring(_index, _length));
		}
		return false;
	}

	private static bool JapaneseVerbContinuation(string _text, int _index, int _previousLength)
	{
		int num = _index - _previousLength;
		if (!japaneseVerbContinuativeStems.Contains(_text.Substring(num, _previousLength)) && !TTSJapaneseWords.IsContinuativeStem(_text, num, _previousLength))
		{
			return false;
		}
		if (!japaneseReadings.TryGetValue("始め", out var value))
		{
			return false;
		}
		if (_index + value.Length <= _text.Length)
		{
			return string.CompareOrdinal(_text, _index, value, 0, value.Length) == 0;
		}
		return false;
	}

	private static bool TryJapaneseCharacterReading(string _text, int _index, out string _reading, out int _length)
	{
		_reading = null;
		_length = 0;
		int num = _index;
		bool flag = _text[_index] == '々';
		while (num > 0 && _text[num] == '々')
		{
			num--;
			if (num > 0 && char.IsLowSurrogate(_text[num]) && char.IsHighSurrogate(_text[num - 1]))
			{
				num--;
			}
		}
		int num2 = HanCharacterLength(_text, num);
		if (num2 == 0 || _text[num] == '々')
		{
			return false;
		}
		string key = _text.Substring(num, num2);
		_length = (flag ? 1 : num2);
		if (flag && japaneseReadings.TryGetValue(key, out _reading))
		{
			return true;
		}
		bool flag2 = japaneseCharacterReadings.TryGetValue(key, out _reading);
		if (!TTSUnihan.TryJapaneseReadings((num2 == 2) ? char.ConvertToUtf32(_text, num) : _text[num], out var readings))
		{
			if (!flag2)
			{
				_length = 0;
			}
			return flag2;
		}
		int num3 = num + num2;
		int num4 = num - 1;
		if (num4 > 0 && char.IsLowSurrogate(_text[num4]) && char.IsHighSurrogate(_text[num4 - 1]))
		{
			num4--;
		}
		bool compound = (num4 >= 0 && HanCharacterLength(_text, num4) > 0) || (num3 < _text.Length && _text[num3] != '々' && HanCharacterLength(_text, num3) > 0);
		string text = JapaneseUnihanReading(readings, _text, num3, compound, out var _suffixLength);
		if (_suffixLength > 0 || !flag2)
		{
			_reading = text;
		}
		if (!flag)
		{
			_length += _suffixLength;
		}
		return !string.IsNullOrEmpty(_reading);
	}

	private static string JapaneseUnihanReading(string _readings, string _text, int _index, bool _compound, out int _suffixLength)
	{
		_suffixLength = 0;
		string text = null;
		string text2 = null;
		string _reading = null;
		bool flag = false;
		int i;
		for (i = 0; _index + i < _text.Length && _text[_index + i] >= 'ぁ' && _text[_index + i] <= 'ゖ'; i++)
		{
		}
		string[] array = _readings.Split(' ');
		foreach (string text3 in array)
		{
			if (text3.Length == 0)
			{
				continue;
			}
			if (text3[0] < 'ぁ' || text3[0] > 'ゖ')
			{
				if (text2 == null)
				{
					text2 = text3;
				}
				continue;
			}
			if (text == null)
			{
				text = text3;
			}
			if (text3.Length > 2 && "うくぐすつぬぶむるい".IndexOf(text3[text3.Length - 1]) >= 0)
			{
				for (int num = Math.Min(i, text3.Length - 2); num > 0; num--)
				{
					if (string.CompareOrdinal(text3, text3.Length - 1 - num, _text, _index, num) == 0)
					{
						flag = true;
					}
				}
			}
			for (int num2 = Math.Min(i, text3.Length - 1); num2 > _suffixLength; num2--)
			{
				if ((num2 != 1 || "うくぐすつぬぶむるい".IndexOf(_text[_index]) >= 0) && string.CompareOrdinal(text3, text3.Length - num2, _text, _index, num2) == 0)
				{
					_reading = text3;
					_suffixLength = num2;
					break;
				}
			}
			if (!_compound)
			{
				JapaneseUnihanInflections(text3, _text, _index, i, ref _reading, ref _suffixLength);
			}
		}
		if (_reading != null)
		{
			return _reading;
		}
		bool flag2 = !flag && i > 0 && "はへをのがにとでもやねよ".IndexOf(_text[_index]) >= 0;
		if (_compound || (i > 0 && !flag2))
		{
			return text2 ?? text;
		}
		return text ?? text2;
	}

	private static void JapaneseUnihanInflections(string _candidate, string _text, int _index, int _kanaLength, ref string _reading, ref int _length)
	{
		if (_kanaLength < 2 || _candidate.Length < 2)
		{
			return;
		}
		char c2 = _candidate[_candidate.Length - 1];
		string text = _candidate.Substring(0, _candidate.Length - 1);
		string[] array;
		switch (c2)
		{
		case 'い':
			array = new string[4] { "く", "くて", "かった", "ければ" };
			foreach (string ending in array)
			{
				JapaneseInflectionMatch(text, ending, 0, _text, _index, _kanaLength, ref _reading, ref _length);
			}
			array = japaneseNegativeEndings;
			foreach (string text3 in array)
			{
				JapaneseInflectionMatch(text, "く" + text3, 0, _text, _index, _kanaLength, ref _reading, ref _length);
			}
			return;
		case 'る':
			if (text.Length >= 2 && "いきぎしじちにひびぴみりえけげせぜてでねへべぺめれ".IndexOf(text[text.Length - 1]) >= 0)
			{
				array = japaneseIchidanEndings;
				foreach (string text2 in array)
				{
					JapaneseInflectionMatch(text, text2, 1, _text, _index, _kanaLength, ref _reading, ref _length);
					JapaneseInflectionMatch(text, "られ" + text2, 1, _text, _index, _kanaLength, ref _reading, ref _length);
					JapaneseInflectionMatch(text, "させ" + text2, 1, _text, _index, _kanaLength, ref _reading, ref _length);
				}
				return;
			}
			break;
		}
		array = japaneseInflectionRows;
		foreach (string text4 in array)
		{
			if (text4[0] == c2)
			{
				string[] array2 = japanesePoliteEndings;
				foreach (string text5 in array2)
				{
					JapaneseInflectionMatch(text, text4[2] + text5, 0, _text, _index, _kanaLength, ref _reading, ref _length);
				}
				array2 = japaneseNegativeEndings;
				foreach (string text6 in array2)
				{
					JapaneseInflectionMatch(text, text4[1] + text6, 0, _text, _index, _kanaLength, ref _reading, ref _length);
				}
				array2 = japaneseIchidanEndings;
				foreach (string text7 in array2)
				{
					JapaneseInflectionMatch(text, text4[3] + text7, 0, _text, _index, _kanaLength, ref _reading, ref _length);
					JapaneseInflectionMatch(text, text4[1] + "れ" + text7, 0, _text, _index, _kanaLength, ref _reading, ref _length);
					JapaneseInflectionMatch(text, text4[1] + "せ" + text7, 0, _text, _index, _kanaLength, ref _reading, ref _length);
				}
				JapaneseInflectionMatch(text, text4[3] + "ば", 0, _text, _index, _kanaLength, ref _reading, ref _length);
				JapaneseInflectionMatch(text, text4[4] + "う", 0, _text, _index, _kanaLength, ref _reading, ref _length);
				int retainedKana = ((c2 == 'う' || c2 == 'つ') ? 1 : 0);
				bool flag = "ぐぬぶむ".IndexOf(c2) >= 0;
				JapaneseInflectionMatch(text, text4[5] + (flag ? "で" : "て"), retainedKana, _text, _index, _kanaLength, ref _reading, ref _length);
				JapaneseInflectionMatch(text, text4[5] + (flag ? "だ" : "た"), retainedKana, _text, _index, _kanaLength, ref _reading, ref _length);
				break;
			}
		}
	}

	private static void JapaneseInflectionMatch(string _stem, string _ending, int _retainedKana, string _text, int _index, int _kanaLength, ref string _reading, ref int _length)
	{
		int num = Math.Max(_length + 1, _ending.Length + _retainedKana);
		if (num > _kanaLength)
		{
			return;
		}
		string text = _stem + _ending;
		for (int num2 = Math.Min(_kanaLength, text.Length - 1); num2 >= num; num2--)
		{
			if (string.CompareOrdinal(text, text.Length - num2, _text, _index, num2) == 0 && JapaneseInflectionBoundary(_text, _index + num2, _ending))
			{
				_reading = text;
				_length = num2;
				break;
			}
		}
	}

	private static bool JapaneseInflectionBoundary(string _text, int _index, string _ending)
	{
		if (_index >= _text.Length || _text[_index] < 'ぁ' || _text[_index] > 'ゖ')
		{
			return true;
		}
		if ("はへをのがにともやねよか".IndexOf(_text[_index]) >= 0)
		{
			return true;
		}
		string[] array = new string[5] { "です", "でした", "だった", "では", "じゃ" };
		foreach (string text in array)
		{
			if (_index + text.Length <= _text.Length && string.CompareOrdinal(_text, _index, text, 0, text.Length) == 0)
			{
				return true;
			}
		}
		if (_ending.EndsWith("て", StringComparison.Ordinal) || _ending.EndsWith("で", StringComparison.Ordinal))
		{
			array = new string[8] { "いる", "いた", "います", "いない", "ください", "おく", "みる", "しまう" };
			foreach (string text2 in array)
			{
				if (_index + text2.Length <= _text.Length && string.CompareOrdinal(_text, _index, text2, 0, text2.Length) == 0)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static string ReadJapanese(string _text, HashSet<int> _readingStarts)
	{
		if (!TryReadKnownWords(_text, japaneseReadings, _allowKana: true, out var _reading, _readingStarts))
		{
			return null;
		}
		return _reading;
	}

	private static bool TryChineseCharacterReading(string _text, int _index, bool _traditional, out string _reading, out int _length)
	{
		_reading = null;
		_length = 0;
		if (HanCharacterLength(_text, _index) == 0)
		{
			return false;
		}
		int num = ((!char.IsSurrogatePair(_text, _index)) ? 1 : 2);
		if (!TTSUnihan.TryMandarinReading((num == 2) ? char.ConvertToUtf32(_text, _index) : _text[_index], _traditional, out _reading))
		{
			return false;
		}
		_length = num;
		return true;
	}

	private static string ReadChinese(string _text, string _localeCode)
	{
		HashSet<int> hashSet = new HashSet<int>();
		if (!TryReadKnownWords(_text, chineseReadings, _allowKana: false, out var _reading, hashSet, LocaleCodeGet(_localeCode) == "zh-TW"))
		{
			return null;
		}
		string[] array = _reading.Split(';');
		List<string> list = new List<string>(SpokenTextElements(_text));
		List<int> list2 = new List<int>();
		int num = 0;
		foreach (string item in list)
		{
			list2.Add(num);
			num += item.Length;
		}
		bool flag = true;
		foreach (char value in _text)
		{
			if ("零〇一二两兩三四五六七八九十百千万萬亿億".IndexOf(value) < 0)
			{
				flag = false;
			}
		}
		if (!flag && array.Length == list.Count + 1)
		{
			int num2 = -1;
			for (int j = 0; j < list.Count; j++)
			{
				if (list[j] == "第")
				{
					num2 = j;
				}
				else if ("零〇一二两兩三四五六七八九十百千万萬亿億".IndexOf(list[j], StringComparison.Ordinal) < 0)
				{
					num2 = -1;
				}
				if (list[j] == "一" && num2 >= 0)
				{
					string text = array[j];
					array[j] = text.Substring(0, text.Length - 1) + "1";
					continue;
				}
				if (list[j] == "只")
				{
					bool flag2 = j > 0 && "零〇一二两兩三四五六七八九十百千万萬亿億几幾这這那每".IndexOf(list[j - 1], StringComparison.Ordinal) >= 0;
					string text2 = array[j];
					array[j] = text2.Substring(0, text2.Length - 1) + (flag2 ? "1" : "3");
				}
				if (j + 1 >= list.Count)
				{
					continue;
				}
				string text3 = array[j + 1];
				if (text3.Length == 0)
				{
					continue;
				}
				if ((list[j] == "一" || list[j] == "不") && j > 0 && list[j - 1] == list[j + 1] && "一不".IndexOf(list[j - 1], StringComparison.Ordinal) < 0 && hashSet.Contains(list2[j]))
				{
					string text4 = array[j];
					array[j] = text4.Substring(0, text4.Length - 1) + "5";
					continue;
				}
				char c2 = text3[text3.Length - 1];
				if (list[j] == "不" && c2 == '4')
				{
					array[j] = array[j].Replace("^4", "^2");
				}
				if (list[j] == "一" && (hashSet.Contains(list2[j]) || !hashSet.Contains(list2[j + 1])) && (j == 0 || list[j - 1] != "第") && c2 >= '1' && c2 <= '4')
				{
					string text5 = array[j];
					array[j] = text5.Substring(0, text5.Length - 1) + ((c2 == '4') ? "2" : "4");
				}
			}
		}
		for (int k = 0; k + 1 < array.Length; k++)
		{
			if (array[k].EndsWith("^3", StringComparison.Ordinal) && array[k + 1].EndsWith("^3", StringComparison.Ordinal))
			{
				array[k] = array[k].Substring(0, array[k].Length - 1) + "2";
			}
		}
		return string.Join(";", array);
	}

	private static LanguageRuleSet BuildChineseNumbers()
	{
		return new LanguageRuleSet
		{
			vowels = "",
			frontVowels = "",
			numberWords = NumberWordsChinese,
			wordExceptions = chineseReadings,
			rules = new PhonemeRule[0]
		};
	}

	private static List<string> NumberWordsChinese(int _value)
	{
		string[] array = new string[10] { "零", "一", "二", "三", "四", "五", "六", "七", "八", "九" };
		List<string> list = new List<string>();
		if (_value == 0)
		{
			return new List<string> { array[0] };
		}
		if (_value >= 100000000)
		{
			list.AddRange(NumberWordsChinese(_value / 100000000));
			list.Add("亿");
			_value %= 100000000;
			if (_value > 0 && _value < 10000000)
			{
				list.Add(array[0]);
			}
		}
		if (_value >= 10000)
		{
			List<string> list2 = NumberWordsChinese(_value / 10000);
			if (list.Count > 0 && _value / 10000 >= 10 && _value / 10000 < 20)
			{
				list2.Insert(0, array[1]);
			}
			list.AddRange(list2);
			list.Add("万");
			_value %= 10000;
			if (_value > 0 && _value < 1000)
			{
				list.Add(array[0]);
			}
		}
		if (_value >= 1000)
		{
			list.Add(array[_value / 1000]);
			list.Add("千");
			_value %= 1000;
			if (_value > 0 && _value < 100)
			{
				list.Add(array[0]);
			}
		}
		if (_value >= 100)
		{
			list.Add(array[_value / 100]);
			list.Add("百");
			_value %= 100;
			if (_value > 0 && _value < 10)
			{
				list.Add(array[0]);
			}
		}
		if (_value >= 10)
		{
			if (_value / 10 > 1 || list.Count > 0)
			{
				list.Add(array[_value / 10]);
			}
			list.Add("十");
			_value %= 10;
		}
		if (_value > 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static bool ContainsThaiScript(string _word)
	{
		foreach (char c2 in _word)
		{
			if (c2 >= 'ก' && c2 <= '๛')
			{
				return true;
			}
		}
		return false;
	}

	private static string PhonemesThai(string _word)
	{
		if (thaiConsonants == null)
		{
			BuildThai();
		}
		if (TryReadKnownWords(_word, thaiReadings, _allowKana: false, out var _reading))
		{
			return _reading;
		}
		if (ThaiSyllableTone(_word) == 0 && TryThaiSyllables(_word, out var _phones))
		{
			return _phones;
		}
		List<string> list = new List<string>();
		int num = 0;
		int num2 = 0;
		while (num2 < _word.Length)
		{
			int num3 = (ThaiReadingBoundary(_word, num2) ? Math.Min(16, _word.Length - num2) : 0);
			while (num3 > 0 && (!ThaiReadingBoundary(_word, num2 + num3) || !thaiReadings.TryGetValue(_word.Substring(num2, num3), out _reading)))
			{
				num3--;
			}
			if (num3 == 0)
			{
				num2++;
				continue;
			}
			if (num2 > num)
			{
				string text = PhonemesThaiFallback(_word.Substring(num, num2 - num));
				if (string.IsNullOrEmpty(text))
				{
					return PhonemesThaiFallback(_word);
				}
				if (text.IndexOfAny("aAeEiIoOuUV&@03".ToCharArray()) < 0)
				{
					num2++;
					continue;
				}
				list.Add((text.IndexOf('^') >= 0) ? text : (text + "^6;"));
			}
			list.Add(_reading);
			num2 += num3;
			num = num2;
		}
		if (list.Count == 0)
		{
			return PhonemesThaiFallback(_word);
		}
		if (num < _word.Length)
		{
			string text2 = PhonemesThaiFallback(_word.Substring(num));
			if (string.IsNullOrEmpty(text2) || text2.IndexOfAny("aAeEiIoOuUV&@03".ToCharArray()) < 0)
			{
				return PhonemesThaiFallback(_word);
			}
			list.Add((text2.IndexOf('^') >= 0) ? text2 : (text2 + "^6;"));
		}
		return string.Join("", list);
	}

	private static bool ThaiReadingBoundary(string _word, int _index)
	{
		if (_index <= 0 || _index >= _word.Length)
		{
			return true;
		}
		if ("ะ\u0e31าำ\u0e34\u0e35\u0e36\u0e37\u0e38\u0e39\u0e47\u0e48\u0e49\u0e4a\u0e4b\u0e4c\u0e4d\u0e3aๆ".IndexOf(_word[_index]) >= 0)
		{
			return false;
		}
		if ("เแโใไ".IndexOf(_word[_index - 1]) >= 0)
		{
			return false;
		}
		return !ThaiInitialCluster(_word[_index - 1], _word[_index]);
	}

	private static string PhonemesThaiFallback(string _word)
	{
		int num = ThaiSyllableTone(_word);
		if (num == 0 && TryThaiSyllables(_word, out var _phones))
		{
			return _phones;
		}
		string text = PhonemesThaiLetters(_word, num != 0);
		if (!string.IsNullOrEmpty(text) && num != 0)
		{
			return text + "^" + num + ";";
		}
		return text;
	}

	private static bool TryThaiSyllables(string _word, out string _phones)
	{
		_phones = null;
		if (_word.Length < 3 || _word.Length > 256)
		{
			return false;
		}
		string text;
		if (_word.IndexOf('\u0e4c') >= 0)
		{
			StringBuilder stringBuilder = new StringBuilder();
			text = _word;
			foreach (char c2 in text)
			{
				if (c2 != '\u0e4c')
				{
					stringBuilder.Append(c2);
					continue;
				}
				while (stringBuilder.Length > 0)
				{
					char key = stringBuilder[stringBuilder.Length - 1];
					stringBuilder.Length--;
					if (thaiConsonants.ContainsKey(key))
					{
						break;
					}
				}
			}
			_word = stringBuilder.ToString();
			if (_word.Length < 3)
			{
				return false;
			}
		}
		string text2 = PhonemesThaiLetters(_word, _singleSyllable: false);
		if (string.IsNullOrEmpty(text2))
		{
			return false;
		}
		int num = 0;
		bool flag = false;
		text = text2;
		foreach (char c3 in text)
		{
			if (c3 != ',')
			{
				bool num2 = "aAeEiIoOuUV&@03".IndexOf(c3) >= 0;
				if (num2 && !flag)
				{
					num++;
				}
				flag = num2;
			}
		}
		if (num < 2)
		{
			return false;
		}
		int[] array = new int[_word.Length + 1];
		int[] array2 = new int[_word.Length];
		string[] array3 = new string[_word.Length];
		for (int num3 = _word.Length - 1; num3 >= 0; num3--)
		{
			array[num3] = int.MaxValue;
			if (ThaiReadingBoundary(_word, num3))
			{
				for (int num4 = Math.Min(16, _word.Length - num3); num4 >= 2; num4--)
				{
					int num5 = num3 + num4;
					if (array[num5] == int.MaxValue || !ThaiReadingBoundary(_word, num5))
					{
						continue;
					}
					string text3 = _word.Substring(num3, num4);
					if (array[num5] + 1 >= array[num3])
					{
						continue;
					}
					int num6 = 1;
					if (!thaiReadings.TryGetValue(text3, out var value))
					{
						int num7 = ThaiSyllableTone(text3);
						string text4 = "";
						if (num7 == 0 && ThaiWeakInitial(text3, 1))
						{
							num7 = ThaiSyllableTone(text3.Substring(1), (text3[0] != 'อ') ? text3[0] : '\0');
							text4 = thaiConsonants[text3[0]] + "A^" + ThaiSyllableTone(text3[0] + "ะ") + ";";
							num6 = 2;
							text3 = text3.Substring(1);
						}
						if (num7 == 0)
						{
							continue;
						}
						value = text4 + PhonemesThaiLetters(text3, _singleSyllable: true) + "^" + num7 + ";";
					}
					if (array[num5] + num6 < array[num3])
					{
						array[num3] = array[num5] + num6;
						array2[num3] = num4;
						array3[num3] = value;
					}
				}
			}
		}
		if (array2[0] == 0)
		{
			return false;
		}
		StringBuilder stringBuilder2 = new StringBuilder();
		for (int j = 0; j < _word.Length; j += array2[j])
		{
			stringBuilder2.Append(array3[j]);
		}
		_phones = stringBuilder2.ToString();
		return true;
	}

	private static int ThaiSyllableTone(string _word, char _leadingClass = '\0')
	{
		bool flag = ThaiSpokenH(_word);
		StringBuilder stringBuilder = new StringBuilder();
		char c2 = '\0';
		int num = -1;
		string text = _word;
		foreach (char c3 in text)
		{
			if (c3 >= '\u0e48' && c3 <= '\u0e4b')
			{
				if (c2 != 0)
				{
					return 0;
				}
				c2 = c3;
				num = stringBuilder.Length;
			}
			else
			{
				stringBuilder.Append(c3);
			}
		}
		_word = stringBuilder.ToString();
		if (_word.Length < 2)
		{
			return 0;
		}
		char c4 = (("เแโใไ".IndexOf(_word[0]) >= 0) ? _word[0] : '\0');
		int num2 = ((c4 != 0) ? 1 : 0);
		if (num2 >= _word.Length || !thaiConsonants.ContainsKey(_word[num2]))
		{
			return 0;
		}
		char c5 = _word[num2++];
		char value = ((_leadingClass == '\0') ? c5 : _leadingClass);
		int num3 = (("กจฎฏดตบปอ".IndexOf(value) < 0) ? (("ขฉฐถผฝศษสห".IndexOf(value) >= 0) ? 1 : 2) : 0);
		if ((c4 != 0 || !ThaiReducedUa(_word, num2)) && (c4 != 'เ' || num2 + 1 != _word.Length || _word[num2] != 'ย') && num2 < _word.Length && (ThaiInitialCluster(c5, _word[num2]) || (c5 == 'ห' && !flag && "งญนมยรลว".IndexOf(_word[num2]) >= 0)))
		{
			num2++;
		}
		if (num >= 0 && num != num2 + ((num2 < _word.Length && "\u0e31\u0e34\u0e35\u0e36\u0e37\u0e38\u0e39".IndexOf(_word[num2]) >= 0) ? 1 : 0))
		{
			return 0;
		}
		string text2 = _word.Substring(num2);
		char c6 = '\0';
		if (text2.Length > 0 && thaiConsonants.TryGetValue(text2[text2.Length - 1], out var value2) && text2 != "อ" && text2 != "\u0e37อ" && text2 != "\u0e31ว" && text2 != "\u0e35ย")
		{
			value2 = ThaiFinalSound(text2[text2.Length - 1], value2);
			if (value2.Length != 1 || "ktpnmNjw".IndexOf(value2[0]) < 0)
			{
				return 0;
			}
			c6 = value2[0];
			text2 = text2.Substring(0, text2.Length - 1);
		}
		bool flag2 = false;
		bool flag3 = false;
		switch (c4)
		{
		case 'ใ':
		case 'ไ':
			if (text2.Length != 0 || c6 != 0)
			{
				return 0;
			}
			flag3 = true;
			break;
		case '\0':
		{
			int num5;
			switch (text2)
			{
			default:
				num5 = ((text2.Length == 0) ? 1 : 0);
				break;
			case "ะ":
			case "\u0e31":
			case "\u0e34":
			case "\u0e36":
			case "\u0e38":
			case "\u0e47อ":
			case "\u0e31วะ":
				num5 = 1;
				break;
			}
			flag2 = (byte)num5 != 0;
			if (text2 == "ำ")
			{
				if (c6 != 0)
				{
					return 0;
				}
				flag3 = true;
			}
			else if (!flag2 && text2 != "า" && text2 != "\u0e35" && text2 != "\u0e37" && text2 != "\u0e37อ" && text2 != "\u0e39" && text2 != "อ" && text2 != "\u0e31ว" && text2 != "ว")
			{
				return 0;
			}
			if (text2 == "\u0e47อ" && (c6 == '\0' || c2 != 0))
			{
				return 0;
			}
			if (text2.Length != 0)
			{
				switch (text2)
				{
				case "\u0e31":
				case "\u0e37":
				case "ว":
					break;
				default:
					goto IL_03fa;
				}
			}
			if (c6 != 0)
			{
				goto IL_03fa;
			}
			goto IL_0413;
		}
		default:
			{
				int num4;
				if (!(text2 == "ะ") && !(text2 == "\u0e47"))
				{
					if (c4 == 'เ')
					{
						switch (text2)
						{
						default:
							num4 = ((text2 == "\u0e37อะ") ? 1 : 0);
							break;
						case "าะ":
						case "อะ":
						case "\u0e35ยะ":
							num4 = 1;
							break;
						}
					}
					else
					{
						num4 = 0;
					}
				}
				else
				{
					num4 = 1;
				}
				flag2 = (byte)num4 != 0;
				if (text2.Length > 0 && !flag2 && (c4 != 'เ' || (text2 != "\u0e35ย" && text2 != "\u0e37อ" && text2 != "า" && text2 != "อ" && text2 != "\u0e34")))
				{
					return 0;
				}
				if ((text2.EndsWith("ะ", StringComparison.Ordinal) && c6 != 0) || (text2 == "\u0e47" && (c6 == '\0' || c2 != 0 || c4 == 'โ')) || (text2 == "\u0e34" && c6 == '\0'))
				{
					return 0;
				}
				flag3 = c4 == 'เ' && text2 == "า";
				break;
			}
			IL_03fa:
			if (!text2.EndsWith("ะ", StringComparison.Ordinal) || c6 == '\0')
			{
				break;
			}
			goto IL_0413;
			IL_0413:
			return 0;
		}
		flag3 = ((c6 != 0) ? ("nmNjw".IndexOf(c6) >= 0) : (flag3 || !flag2));
		switch (c2)
		{
		case '\u0e48':
			if (num3 != 2)
			{
				return 7;
			}
			return 8;
		case '\u0e49':
			if (num3 != 2)
			{
				return 8;
			}
			return 9;
		case '\u0e4a':
			if (num3 != 0)
			{
				return 0;
			}
			return 9;
		case '\u0e4b':
			if (num3 != 0 && (num3 != 2 || flag3))
			{
				return 0;
			}
			return 10;
		default:
			if (flag3)
			{
				if (num3 != 1)
				{
					return 6;
				}
				return 10;
			}
			if (num3 != 2)
			{
				return 7;
			}
			if (!flag2)
			{
				return 8;
			}
			return 9;
		}
	}

	private static bool ThaiSpokenH(string _word)
	{
		if (_word.Length < 3)
		{
			return false;
		}
		int num = (("เแโ".IndexOf(_word[0]) >= 0) ? 1 : 0);
		if (num + 3 == _word.Length && _word[num] == 'ห' && (_word[num + 1] == '\u0e48' || _word[num + 1] == '\u0e49'))
		{
			return "งญนมยรลว".IndexOf(_word[num + 2]) >= 0;
		}
		return false;
	}

	private static string PhonemesThaiLetters(string _word, bool _singleSyllable)
	{
		bool flag = ThaiSpokenH(_word);
		StringBuilder stringBuilder = new StringBuilder();
		string text = _word;
		foreach (char c2 in text)
		{
			if (c2 >= '\u0e48' && c2 <= '\u0e4b')
			{
				continue;
			}
			switch (c2)
			{
			case '\u0e4c':
				while (stringBuilder.Length > 0)
				{
					char key = stringBuilder[stringBuilder.Length - 1];
					stringBuilder.Length--;
					if (thaiConsonants.ContainsKey(key))
					{
						break;
					}
				}
				break;
			case 'ก':
			case 'ข':
			case 'ฃ':
			case 'ค':
			case 'ฅ':
			case 'ฆ':
			case 'ง':
			case 'จ':
			case 'ฉ':
			case 'ช':
			case 'ซ':
			case 'ฌ':
			case 'ญ':
			case 'ฎ':
			case 'ฏ':
			case 'ฐ':
			case 'ฑ':
			case 'ฒ':
			case 'ณ':
			case 'ด':
			case 'ต':
			case 'ถ':
			case 'ท':
			case 'ธ':
			case 'น':
			case 'บ':
			case 'ป':
			case 'ผ':
			case 'ฝ':
			case 'พ':
			case 'ฟ':
			case 'ภ':
			case 'ม':
			case 'ย':
			case 'ร':
			case 'ฤ':
			case 'ล':
			case 'ฦ':
			case 'ว':
			case 'ศ':
			case 'ษ':
			case 'ส':
			case 'ห':
			case 'ฬ':
			case 'อ':
			case 'ฮ':
			case 'ฯ':
			case 'ะ':
			case '\u0e31':
			case 'า':
			case 'ำ':
			case '\u0e34':
			case '\u0e35':
			case '\u0e36':
			case '\u0e37':
			case '\u0e38':
			case '\u0e39':
			case '\u0e3a':
			case '\u0e3b':
			case '\u0e3c':
			case '\u0e3d':
			case '\u0e3e':
			case '฿':
			case 'เ':
			case 'แ':
			case 'โ':
			case 'ใ':
			case 'ไ':
			case 'ๅ':
			case 'ๆ':
			case '\u0e47':
			case '\u0e48':
			case '\u0e49':
			case '\u0e4a':
			case '\u0e4b':
			case '\u0e4d':
			case '\u0e4e':
			case '๏':
			case '๐':
			case '๑':
			case '๒':
			case '๓':
			case '๔':
			case '๕':
			case '๖':
			case '๗':
			case '๘':
			case '๙':
			case '๚':
			case '๛':
				stringBuilder.Append(c2);
				break;
			}
		}
		_word = stringBuilder.ToString().Replace("\u0e4dา", "ำ");
		List<string> list = new List<string>();
		char c3 = '\0';
		bool flag2 = false;
		for (int j = 0; j < _word.Length; j++)
		{
			char c4 = _word[j];
			if ("เแโใไ".IndexOf(c4) >= 0)
			{
				c3 = c4;
				flag2 = false;
				continue;
			}
			if (thaiVowels.TryGetValue(c4, out var value))
			{
				if (value.Length <= 0)
				{
					continue;
				}
				if (c4 == '\u0e31' && j + 1 < _word.Length && _word[j + 1] == 'ว')
				{
					value = "u,A";
					j++;
					if (_singleSyllable && j + 2 == _word.Length && _word[j + 1] == 'ะ')
					{
						j++;
					}
				}
				list.Add(value);
				flag2 = false;
				continue;
			}
			if (!thaiConsonants.TryGetValue(c4, out value))
			{
				return null;
			}
			bool flag3 = (c3 == '\0' && ThaiReducedUa(_word, j + 1)) || (c3 == 'เ' && j + 2 == _word.Length && _word[j + 1] == 'ย');
			if (c4 == 'ห' && j + 1 < _word.Length && "งญนมยรลว".IndexOf(_word[j + 1]) >= 0 && !flag2 && !flag3 && !flag)
			{
				continue;
			}
			if (c3 == '\0' && (flag2 || (j == 1 && _word[0] == 'อ')) && ThaiReducedUa(_word, j))
			{
				list.Add("u,A");
				flag2 = false;
				continue;
			}
			if (((c4 == 'อ') & flag2) && c3 == '\0')
			{
				list.Add((_singleSyllable && j > 0 && _word[j - 1] == '\u0e47') ? "O" : "OO");
				flag2 = false;
				continue;
			}
			bool flag4 = list.Count > 0 && c3 == '\0' && (j + 1 == _word.Length || "เแโใไ".IndexOf(_word[j + 1]) >= 0);
			bool flag5 = ThaiWeakInitial(_word, j);
			if (flag2 && c3 == '\0' && ((flag5 | flag4) || (value != "r" && value != "l" && value != "w" && value != "j")))
			{
				list.Add(flag5 ? "A" : "o");
			}
			if (_singleSyllable && list.Count > 0 && c3 == '\0' && j + 1 == _word.Length)
			{
				flag4 = true;
			}
			if (flag4)
			{
				value = ThaiFinalSound(c4, value);
			}
			if (value.Length > 0)
			{
				list.Add(value);
			}
			if (c3 != 0)
			{
				if (j + 1 < _word.Length && ThaiInitialCluster(c4, _word[j + 1]))
				{
					list.Add(thaiConsonants[_word[++j]]);
				}
				string text2 = _word.Substring(j + 1);
				int num = 0;
				string text3 = thaiVowels[c3];
				if (c3 == 'เ')
				{
					if (text2.StartsWith("\u0e35ย", StringComparison.Ordinal))
					{
						text3 = "i,A";
						num = ((_singleSyllable && text2 == "\u0e35ยะ") ? 3 : 2);
					}
					else if (text2.StartsWith("\u0e37อ", StringComparison.Ordinal))
					{
						text3 = "U,A";
						num = ((_singleSyllable && text2 == "\u0e37อะ") ? 3 : 2);
					}
					else if (text2.StartsWith("าะ", StringComparison.Ordinal))
					{
						text3 = "O";
						num = 2;
					}
					else if (text2.StartsWith("า", StringComparison.Ordinal))
					{
						text3 = "aU";
						num = 1;
					}
					else if (text2.StartsWith("อะ", StringComparison.Ordinal))
					{
						text3 = "@";
						num = 2;
					}
					else if (text2.StartsWith("อ", StringComparison.Ordinal))
					{
						text3 = "@@";
						num = 1;
					}
					else if (text2.StartsWith("\u0e34", StringComparison.Ordinal))
					{
						text3 = "@@";
						num = 1;
					}
					else if (text2 == "ย")
					{
						text3 = "@@";
					}
				}
				if (num == 0 && (text2.StartsWith("ะ", StringComparison.Ordinal) || text2.StartsWith("\u0e47", StringComparison.Ordinal)))
				{
					text3 = text3.Substring(0, 1);
					num = 1;
				}
				list.Add(text3);
				j += num;
				c3 = '\0';
				flag2 = false;
			}
			else
			{
				flag2 = !flag4;
			}
		}
		return string.Join(",", list);
	}

	private static bool ThaiWeakInitial(string _word, int _index)
	{
		if (_index != 1 || _word.Length < 3 || "ขฉถผฝศษสกจดตปอคฆชฌซฑฒทธพฟภฮ".IndexOf(_word[0]) < 0 || "งญณนมยรลว".IndexOf(_word[1]) < 0 || ThaiInitialCluster(_word[0], _word[1]))
		{
			return false;
		}
		if ((_word[1] == 'ร' && "ศษสดทฟ".IndexOf(_word[0]) >= 0) || (_word[0] == 'ฟ' && _word[1] == 'ล') || (_word[0] == 'อ' && _word[1] == 'ย'))
		{
			return false;
		}
		if ("ะ\u0e31าำ\u0e34\u0e35\u0e36\u0e37\u0e38\u0e39อ".IndexOf(_word[2]) >= 0)
		{
			return true;
		}
		if (_word.Length != 3 || !thaiConsonants.TryGetValue(_word[2], out var value))
		{
			return false;
		}
		value = ThaiFinalSound(_word[2], value);
		if (value.Length == 1)
		{
			return "ktpnmN".IndexOf(value[0]) >= 0;
		}
		return false;
	}

	private static bool ThaiReducedUa(string _word, int _index)
	{
		if (_index <= 0 || _index + 2 != _word.Length || _word[_index] != 'ว' || !thaiConsonants.TryGetValue(_word[_index + 1], out var value))
		{
			return false;
		}
		value = ThaiFinalSound(_word[_index + 1], value);
		if (value.Length == 1)
		{
			return "ktpnmNj".IndexOf(value[0]) >= 0;
		}
		return false;
	}

	private static bool ThaiInitialCluster(char _first, char _second)
	{
		return _second switch
		{
			'ร' => "กขคตปผพ".IndexOf(_first) >= 0, 
			'ล' => "กขคปผพ".IndexOf(_first) >= 0, 
			'ว' => "กขค".IndexOf(_first) >= 0, 
			_ => false, 
		};
	}

	private static string ThaiFinalSound(char _letter, string _fallback)
	{
		if ("กขคฆ".IndexOf(_letter) >= 0)
		{
			return "k";
		}
		if ("จชซฎฏฐฑฒดตถทธศษส".IndexOf(_letter) >= 0)
		{
			return "t";
		}
		if ("บปพฟภ".IndexOf(_letter) >= 0)
		{
			return "p";
		}
		if ("ญณนรลฬ".IndexOf(_letter) >= 0)
		{
			return "n";
		}
		return _fallback;
	}

	private static void BuildThai()
	{
		thaiConsonants = new Dictionary<char, string>
		{
			{ 'ก', "k" },
			{ 'ข', "kh" },
			{ 'ค', "kh" },
			{ 'ฆ', "kh" },
			{ 'ง', "N" },
			{ 'จ', "tS" },
			{ 'ฉ', "tSh" },
			{ 'ช', "tSh" },
			{ 'ซ', "s" },
			{ 'ฌ', "tSh" },
			{ 'ญ', "j" },
			{ 'ฎ', "d" },
			{ 'ฏ', "t" },
			{ 'ฐ', "th" },
			{ 'ฑ', "th" },
			{ 'ฒ', "th" },
			{ 'ณ', "n" },
			{ 'ด', "d" },
			{ 'ต', "t" },
			{ 'ถ', "th" },
			{ 'ท', "th" },
			{ 'ธ', "th" },
			{ 'น', "n" },
			{ 'บ', "b" },
			{ 'ป', "p" },
			{ 'ผ', "ph" },
			{ 'ฝ', "f" },
			{ 'พ', "ph" },
			{ 'ฟ', "f" },
			{ 'ภ', "ph" },
			{ 'ม', "m" },
			{ 'ย', "j" },
			{ 'ร', "r" },
			{ 'ล', "l" },
			{ 'ว', "w" },
			{ 'ศ', "s" },
			{ 'ษ', "s" },
			{ 'ส', "s" },
			{ 'ห', "h" },
			{ 'ฬ', "l" },
			{ 'อ', "" },
			{ 'ฮ', "h" }
		};
		thaiVowels = new Dictionary<char, string>
		{
			{ 'ะ', "A" },
			{ '\u0e31', "A" },
			{ 'า', "AA" },
			{ 'ำ', "A,m" },
			{ '\u0e34', "I" },
			{ '\u0e35', "ii" },
			{ '\u0e36', "U" },
			{ '\u0e37', "UU" },
			{ '\u0e38', "U" },
			{ '\u0e39', "uu" },
			{ 'เ', "ee" },
			{ 'แ', "&&" },
			{ 'โ', "oo" },
			{ 'ใ', "aI" },
			{ 'ไ', "aI" },
			{ 'ฤ', "r,U" },
			{ '\u0e47', "" },
			{ '\u0e48', "" },
			{ '\u0e49', "" },
			{ '\u0e4a', "" },
			{ '\u0e4b', "" },
			{ 'ๆ', "" }
		};
	}

	private static LanguageRuleSet BuildThaiNumbers()
	{
		return new LanguageRuleSet
		{
			vowels = "",
			frontVowels = "",
			numberWords = NumberWordsThai,
			wordExceptions = thaiReadings,
			rules = new PhonemeRule[0]
		};
	}

	private static List<string> NumberWordsThai(int _value)
	{
		string[] array = new string[10] { "ศ\u0e39นย", "หน\u0e36\u0e48ง", "สอง", "สาม", "ส\u0e35\u0e48", "ห\u0e49า", "หก", "เจ\u0e47ด", "แปด", "เก\u0e49า" };
		List<string> list = new List<string>();
		if (_value == 0)
		{
			return new List<string> { array[0] };
		}
		if (_value >= 1000000)
		{
			list.AddRange(NumberWordsThai(_value / 1000000));
			list.Add("ล\u0e49าน");
			_value %= 1000000;
		}
		if (_value >= 100000)
		{
			list.Add(array[_value / 100000]);
			list.Add("แสน");
			_value %= 100000;
		}
		if (_value >= 10000)
		{
			list.Add(array[_value / 10000]);
			list.Add("หม\u0e37\u0e48น");
			_value %= 10000;
		}
		if (_value >= 1000)
		{
			list.Add(array[_value / 1000]);
			list.Add("พ\u0e31น");
			_value %= 1000;
		}
		if (_value >= 100)
		{
			list.Add(array[_value / 100]);
			list.Add("ร\u0e49อย");
			_value %= 100;
		}
		if (_value >= 10)
		{
			if (_value / 10 == 2)
			{
				list.Add("ย\u0e35\u0e48");
			}
			else if (_value / 10 > 2)
			{
				list.Add(array[_value / 10]);
			}
			list.Add("ส\u0e34บ");
			if (_value % 10 == 1)
			{
				list.Add("เอ\u0e47ด");
				_value = 0;
			}
			_value %= 10;
		}
		if (_value > 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}

	private static bool ContainsArabicScript(string _word)
	{
		foreach (char c2 in _word)
		{
			if (c2 >= 'ء' && c2 <= 'ۿ')
			{
				return true;
			}
		}
		return false;
	}

	private static string ArabicReadingGet(string _word)
	{
		_word = _word.Replace("ـ", "");
		if (_word.IndexOf('ٱ') >= 0)
		{
			string text = _word.Replace('ٱ', 'ا');
			string text2 = ArabicReadingGet(text);
			if (!(text2 == text))
			{
				return text2;
			}
			return _word;
		}
		if (arabicReadings.TryGetValue(_word, out var value))
		{
			return value;
		}
		string text3 = _word;
		for (int i = 0; i < text3.Length; i++)
		{
			if (char.GetUnicodeCategory(text3[i]) == UnicodeCategory.NonSpacingMark)
			{
				return ArabicMarkedReadingGet(_word);
			}
		}
		if (_word.Length > 4 && (_word[0] == 'و' || _word[0] == 'ف'))
		{
			string text4 = _word.Substring(1);
			if (text4.StartsWith("بال", StringComparison.Ordinal) || text4.StartsWith("كال", StringComparison.Ordinal) || text4.StartsWith("لل", StringComparison.Ordinal))
			{
				string text5 = ArabicReadingGet(text4);
				if (text5 != text4)
				{
					return ((_word[0] == 'و') ? "و\u064e" : "ف\u064e") + text5;
				}
			}
		}
		string text6 = _word;
		string text7 = "";
		if (_word.StartsWith("لل", StringComparison.Ordinal))
		{
			text7 = "ل\u0650";
			text6 = "ا" + _word.Substring(1);
		}
		else if (_word.Length > 3 && _word[1] == 'ا' && _word[2] == 'ل')
		{
			switch (_word[0])
			{
			case 'و':
				text7 = "و\u064e";
				break;
			case 'ف':
				text7 = "ف\u064e";
				break;
			case 'ب':
				text7 = "ب\u0650";
				break;
			case 'ك':
				text7 = "ك\u064e";
				break;
			}
			if (text7.Length > 0)
			{
				text6 = _word.Substring(1);
			}
		}
		if (arabicReadings.TryGetValue(text6, out value))
		{
			return text7 + ((text7 == "ل\u0650" && value.StartsWith("ال", StringComparison.Ordinal)) ? value.Substring(1) : value);
		}
		if (text6.StartsWith("ال", StringComparison.Ordinal) && arabicReadings.TryGetValue(text6.Substring(2), out value))
		{
			return text7 + ((text7 == "ل\u0650") ? "ل" : "ال") + value;
		}
		string text8 = ArabicFeminineReadingGet(text6);
		if (text8 != text6)
		{
			return text7 + ((text7 == "ل\u0650" && text8.StartsWith("ال", StringComparison.Ordinal)) ? text8.Substring(1) : text8);
		}
		string text9 = ArabicSuffixedReadingGet(_word);
		if (text9 != _word)
		{
			return text9;
		}
		text6 = _word;
		text7 = "";
		for (int j = 0; j < 2; j++)
		{
			if (text6.Length <= 3)
			{
				break;
			}
			char c2 = text6[0];
			if (((j == 0) ? "وفبكل" : "بكل").IndexOf(c2) < 0 || (j == 1 && _word[0] != 'و' && _word[0] != 'ف'))
			{
				break;
			}
			text7 = text7 + c2 + ((c2 == 'ب' || c2 == 'ل') ? "\u0650" : "\u064e");
			text6 = text6.Substring(1);
			if (arabicReadings.TryGetValue(text6, out value))
			{
				return text7 + value;
			}
			text8 = ArabicFeminineReadingGet(text6);
			if (text8 != text6)
			{
				return text7 + text8;
			}
		}
		return _word;
	}

	private static string ArabicFeminineReadingGet(string _word)
	{
		if (_word.Length < 4 || _word.Length > 32 || arabicReadings.ContainsKey(_word))
		{
			return _word;
		}
		string[] array = new string[3] { "ات", "تان", "تين" };
		string[] array2 = new string[3] { "ات", "ت\u064eان", "ت\u064eي\u0652ن" };
		for (int i = 0; i < array.Length; i++)
		{
			if (!_word.EndsWith(array[i], StringComparison.Ordinal))
			{
				continue;
			}
			string text = _word.Substring(0, _word.Length - array[i].Length) + "ة";
			string text2 = "";
			if (!arabicReadings.TryGetValue(text, out var value))
			{
				if (text.StartsWith("ال", StringComparison.Ordinal))
				{
					if (!arabicReadings.TryGetValue(text.Substring(2), out value))
					{
						continue;
					}
					text2 = "ال";
				}
				else
				{
					if (!arabicReadings.TryGetValue("ال" + text, out value) || !value.StartsWith("ال", StringComparison.Ordinal))
					{
						continue;
					}
					value = value.Substring(2);
					while (value.Length > 0 && char.GetUnicodeCategory(value[0]) == UnicodeCategory.NonSpacingMark)
					{
						value = value.Substring(1);
					}
					if (value.Length == 0)
					{
						continue;
					}
					for (int j = 1; j < value.Length && char.GetUnicodeCategory(value[j]) == UnicodeCategory.NonSpacingMark; j++)
					{
						if (value[j] == '\u0651')
						{
							value = value.Remove(j, 1);
							break;
						}
					}
				}
			}
			int num = value.Length - 1;
			while (num >= 0 && char.GetUnicodeCategory(value[num]) == UnicodeCategory.NonSpacingMark)
			{
				num--;
			}
			if (num >= 1 && value[num] == 'ة')
			{
				return text2 + value.Substring(0, num) + array2[i];
			}
		}
		return _word;
	}

	private static string ArabicSuffixedReadingGet(string _word)
	{
		int _suffixStart;
		return ArabicAttachedReadingGet(_word, out _suffixStart);
	}

	private static string ArabicAttachedReadingGet(string _word, out int _suffixStart)
	{
		_suffixStart = -1;
		if (_word.Length < 4)
		{
			return _word;
		}
		string[] array = new string[11]
		{
			"كما", "هما", "كم", "كن", "هم", "هن", "نا", "ها", "ك", "ه",
			"ي"
		};
		string[] array2 = new string[11]
		{
			"ك\u064fم\u064eا", "ه\u064fم\u064eا", "ك\u064fم\u0652", "ك\u064fن\u0651\u064e", "ه\u064fم\u0652", "ه\u064fن\u0651\u064e", "ن\u064eا", "ه\u064eا", "ك\u064e", "ه\u064f",
			"\u0650ي"
		};
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i];
			if (!_word.EndsWith(text, StringComparison.Ordinal) || _word.Length - text.Length < 3)
			{
				continue;
			}
			string text2 = _word.Substring(0, _word.Length - text.Length);
			if ("اىيوة".IndexOf(text2[text2.Length - 1]) >= 0)
			{
				continue;
			}
			string text3 = "";
			for (int j = 0; j <= 2; j++)
			{
				if (text2.Length < 3)
				{
					break;
				}
				if (text2.StartsWith("ال", StringComparison.Ordinal))
				{
					break;
				}
				string text4 = ArabicFeminineReadingGet(text2);
				if (arabicReadings.TryGetValue(text2, out var value) || (text2.EndsWith("ت", StringComparison.Ordinal) && arabicReadings.TryGetValue(text2.Substring(0, text2.Length - 1) + "ة", out value)) || (value = text4) != text2)
				{
					int num = value.Length - 1;
					while (num >= 0 && char.GetUnicodeCategory(value[num]) == UnicodeCategory.NonSpacingMark)
					{
						num--;
					}
					string text5 = ((value.IndexOf('\u0651', num + 1) >= 0) ? "\u0651" : "");
					value = value.Substring(0, num + 1);
					if (value.EndsWith("ة", StringComparison.Ordinal))
					{
						value = value.Substring(0, value.Length - 1) + "ت";
					}
					string text6 = ((text != "ي" && (text3.EndsWith("ب\u0650", StringComparison.Ordinal) || text3.EndsWith("ل\u0650", StringComparison.Ordinal) || text3.EndsWith("ك\u064e", StringComparison.Ordinal))) ? "\u0650" : "");
					string text7 = array2[i];
					if (text6 == "\u0650" && text7.StartsWith("ه\u064f", StringComparison.Ordinal))
					{
						text7 = "ه\u0650" + text7.Substring(2);
					}
					_suffixStart = _word.Length - text.Length;
					return text3 + value + text5 + text6 + text7;
				}
				if (j == 2 || (j == 1 && _word[0] != 'و' && _word[0] != 'ف'))
				{
					break;
				}
				char c2 = text2[0];
				if (((j == 0) ? "وفبكل" : "بكل").IndexOf(c2) < 0)
				{
					break;
				}
				text3 = text3 + c2 + ((c2 == 'ب' || c2 == 'ل') ? "\u0650" : "\u064e");
				text2 = text2.Substring(1);
			}
		}
		return _word;
	}

	private static string ArabicMarkedReadingGet(string _word)
	{
		StringBuilder stringBuilder = new StringBuilder();
		string text = _word;
		foreach (char value in text)
		{
			if (char.GetUnicodeCategory(value) != UnicodeCategory.NonSpacingMark)
			{
				stringBuilder.Append(value);
			}
		}
		string text2 = stringBuilder.ToString();
		string text3 = ArabicReadingGet(text2);
		int _suffixStart = -1;
		if (!arabicReadings.ContainsKey(text2))
		{
			ArabicAttachedReadingGet(text2, out _suffixStart);
		}
		int j = 0;
		int num = -1;
		text = _word;
		for (int i = 0; i < text.Length; i++)
		{
			char c2 = text[i];
			int k;
			for (k = j; k < text3.Length && char.GetUnicodeCategory(text3[k]) == UnicodeCategory.NonSpacingMark; k++)
			{
			}
			if (char.GetUnicodeCategory(c2) == UnicodeCategory.NonSpacingMark)
			{
				if (text3.IndexOf(c2, j, k - j) >= 0)
				{
					continue;
				}
				string text4 = text3.Substring(j, k - j);
				if (_suffixStart >= 0 && num == text2.Length - 1 && text2[num] == 'ك' && c2 == '\u0650' && text4 == "\u064e")
				{
					text3 = text3.Substring(0, j) + "\u0650" + text3.Substring(k);
					continue;
				}
				bool num2 = num >= 0 && (num == _suffixStart - 1 || (num == text2.Length - 1 && "اىوي".IndexOf(text2[num]) < 0));
				bool flag = c2 == '\u0652' && text4.Length == 0 && j > 1 && text3[j - 1] == 'ل' && (text3[j - 2] == 'ا' || (j > 2 && text3[j - 2] == '\u0650' && text3[j - 3] == 'ل'));
				if ((!num2 && !flag) || (c2 != '\u0652' && ArabicHarakatVowel(c2) == null) || text4.IndexOfAny("\u064e\u0650\u064f\u064b\u064d\u064c\u0652".ToCharArray()) >= 0)
				{
					return _word;
				}
				text3 = text3.Insert(k, c2.ToString());
				if (c2 == '\u0650' && num == _suffixStart - 1 && k + 2 < text3.Length && text3[k + 1] == 'ه' && text3[k + 2] == '\u064f')
				{
					text3 = text3.Substring(0, k + 2) + "\u0650" + text3.Substring(k + 3);
				}
			}
			else
			{
				if (k >= text3.Length || text3[k] != c2)
				{
					return _word;
				}
				j = k + 1;
				num++;
			}
		}
		for (; j < text3.Length && char.GetUnicodeCategory(text3[j]) == UnicodeCategory.NonSpacingMark; j++)
		{
		}
		if (j != text3.Length)
		{
			return _word;
		}
		return text3;
	}

	private static string PhonemesArabic(string _word)
	{
		if (arabicLetters == null)
		{
			BuildArabic();
		}
		_word = ArabicReadingGet(_word);
		List<char> list = new List<char>();
		List<string> list2 = new List<string>();
		string text = _word;
		for (int i = 0; i < text.Length; i++)
		{
			char c2 = text[i];
			if (c2 == 'ـ')
			{
				continue;
			}
			if (char.GetUnicodeCategory(c2) == UnicodeCategory.NonSpacingMark)
			{
				if (list2.Count > 0)
				{
					list2[list2.Count - 1] += c2;
				}
				continue;
			}
			if (!arabicLetters.ContainsKey(c2) && c2 != 'و' && c2 != 'ي')
			{
				return null;
			}
			list.Add(c2);
			list2.Add("");
		}
		List<string> list3 = new List<string>();
		bool flag = false;
		int num = -1;
		int num2 = ((list.Count > 3 && (list[0] == 'و' || list[0] == 'ف')) ? 1 : 0);
		if (list.Count > num2 + 3 && "بكل".IndexOf(list[num2]) >= 0 && (list[num2 + 1] == 'ا' || list[num2 + 1] == 'ٱ') && list[num2 + 2] == 'ل')
		{
			num2++;
		}
		else if (list.Count > num2 + 2 && list[num2] == 'ل' && list[num2 + 1] == 'ل')
		{
			num2++;
		}
		if (list.Count > num2 + 2 && (list[num2] == 'ا' || list[num2] == 'ٱ') && list[num2 + 1] == 'ل' && (list2[num2 + 1].Length == 0 || list2[num2 + 1] == "\u0652"))
		{
			num = num2 + 2;
		}
		else if (num2 > 0 && list.Count > num2 + 1 && list[num2] == 'ل' && list[num2 - 1] == 'ل' && (list2[num2].Length == 0 || list2[num2] == "\u0652"))
		{
			num = num2 + 1;
		}
		if (num >= 2)
		{
			for (int j = 0; j < num2; j++)
			{
				if (list2[j].Length == 0)
				{
					list2[j] = ((list[j] == 'ب' || list[j] == 'ل') ? "\u0650" : "\u064e");
				}
			}
		}
		for (int k = 0; k < list.Count; k++)
		{
			if (num >= 2 && k == num2)
			{
				if (num2 == 0)
				{
					list3.Add("A");
				}
				if ("تثدذرزسشصضطظلن".IndexOf(list[num]) < 0)
				{
					list3.Add("l");
				}
				k = num - 1;
				continue;
			}
			char c3 = list[k];
			string text2 = list2[k];
			if (c3 == 'ا' && k == list.Count - 1 && k > 1 && list[k - 1] == 'و' && (list2[k - 1].IndexOf('\u0652') >= 0 || list2[k - 2].IndexOf('\u064f') >= 0))
			{
				continue;
			}
			string text3 = null;
			text = text2;
			for (int i = 0; i < text.Length; i++)
			{
				string text4 = ArabicHarakatVowel(text[i]);
				if (text4 != null)
				{
					text3 = text4;
				}
			}
			bool flag2 = text2.IndexOfAny(new char[3] { '\u064b', '\u064d', '\u064c' }) >= 0;
			string text5 = c3 switch
			{
				'ي' => "j", 
				'و' => "w", 
				_ => arabicLetters[c3], 
			};
			if (c3 == 'ة')
			{
				text5 = ((text3 != null) ? "t" : "h");
			}
			if ((c3 == 'ا' || c3 == 'ٱ' || c3 == 'أ' || c3 == 'إ' || c3 == 'ؤ' || c3 == 'ئ') && (text3 != null || text2.IndexOf('\u0652') >= 0))
			{
				text5 = "";
			}
			if ((text3 == null && text2.IndexOf('\u0652') < 0 && text2.IndexOf('\u0651') < 0) & flag)
			{
				bool flag3 = k + 1 < list.Count && list[k + 1] == 'ا' && list2[k + 1].Length == 0;
				if (c3 == 'و')
				{
					text5 = ((flag3 && k + 2 < list.Count) ? "w" : "uu");
				}
				if (c3 == 'ي')
				{
					text5 = (flag3 ? "j" : "ii");
				}
				if (c3 == 'ا' || c3 == 'ى')
				{
					text5 = "AA";
				}
				if (((c3 == 'و') & flag3) && k + 2 == list.Count)
				{
					k++;
				}
			}
			int num3;
			switch (text5)
			{
			default:
				num3 = ((text5 == "ii") ? 1 : 0);
				break;
			case "A":
			case "AA":
			case "I":
			case "u":
			case "i":
			case "uu":
				num3 = 1;
				break;
			}
			bool flag4 = (byte)num3 != 0;
			if (flag && !flag4 && text5.Length > 0)
			{
				list3.Add("A");
			}
			if (text5.Length > 0)
			{
				list3.Add(text5);
			}
			if ((text2.IndexOf('\u0651') >= 0 || (k == num && "تثدذرزسشصضطظلن".IndexOf(c3) >= 0)) && !flag4 && text5.Length > 0)
			{
				list3.Add(text5);
			}
			if (text3 != null)
			{
				char c4 = ((k + 1 < list.Count) ? list[k + 1] : '\0');
				string text6 = ((k + 1 < list.Count) ? list2[k + 1] : "");
				bool flag5 = k + 2 < list.Count && list[k + 2] == 'ا' && list2[k + 2].Length == 0;
				if (!flag2 && (num < 0 || k + 1 != num2) && text6.Length == 0 && ((text3 == "A" && (c4 == 'ا' || c4 == 'ى')) || (text3 == "U" && c4 == 'و' && (!flag5 || k + 3 == list.Count)) || (text3 == "I" && c4 == 'ي' && !flag5)))
				{
					string text7 = ((text3 == "U") ? "u" : ((text3 == "I") ? "i" : "A"));
					list3.Add(text7 + text7);
					k++;
				}
				else
				{
					list3.Add(text3);
				}
				if (flag2)
				{
					list3.Add("n");
					if ((c4 == 'ا' || (c4 == 'ى' && k + 2 == list.Count)) && text3 == "A" && text6.Length == 0)
					{
						k++;
					}
				}
			}
			if (text2.IndexOf('\u0670') >= 0)
			{
				list3.Add("A");
			}
			flag = !flag4 && text5.Length > 0 && text3 == null && text2.IndexOf('\u0652') < 0 && text2.IndexOf('\u0670') < 0;
		}
		return string.Join(",", list3);
	}

	private static string ArabicHarakatVowel(char _char)
	{
		switch (_char)
		{
		case '\u064b':
		case '\u064e':
			return "A";
		case '\u064d':
		case '\u0650':
			return "I";
		case '\u064c':
		case '\u064f':
			return "U";
		default:
			return null;
		}
	}

	private static void BuildArabic()
	{
		arabicLetters = new Dictionary<char, string>
		{
			{ 'ا', "A" },
			{ 'ٱ', "A" },
			{ 'آ', "AA" },
			{ 'أ', "A" },
			{ 'إ', "I" },
			{ 'ى', "A" },
			{ 'ة', "A" },
			{ 'ؤ', "u" },
			{ 'ئ', "i" },
			{ 'ء', "" },
			{ 'ب', "b" },
			{ 'ت', "t" },
			{ 'ث', "T" },
			{ 'ج', "dZ" },
			{ 'ح', "h" },
			{ 'خ', "x" },
			{ 'د', "d" },
			{ 'ذ', "D" },
			{ 'ر', "r" },
			{ 'ز', "z" },
			{ 'س', "s" },
			{ 'ش', "S" },
			{ 'ص', "s" },
			{ 'ض', "d" },
			{ 'ط', "t" },
			{ 'ظ', "z" },
			{ 'ع', "" },
			{ 'غ', "g" },
			{ 'ف', "f" },
			{ 'ق', "k" },
			{ 'ك', "k" },
			{ 'ل', "l" },
			{ 'م', "m" },
			{ 'ن', "n" },
			{ 'ه', "h" }
		};
	}

	private static LanguageRuleSet BuildArabicNumbers()
	{
		return new LanguageRuleSet
		{
			vowels = "",
			frontVowels = "",
			numberWords = NumberWordsArabic,
			wordExceptions = new Dictionary<string, string>
			{
				{ "صفر", "s,I,f,r" },
				{ "واحد", "w,A,h,I,d" },
				{ "اثنان", "I,T,n,A,n" },
				{ "واحدة", "w,AA,h,I,d,A" },
				{ "اثنتان", "I,T,n,A,t,AA,n" },
				{ "ثلاث", "T,A,l,AA,T" },
				{ "أربع", "A,r,b,A" },
				{ "خمس", "x,A,m,s" },
				{ "ست", "s,I,t,t" },
				{ "سبع", "s,A,b" },
				{ "ثماني", "T,A,m,AA,n,i" },
				{ "تسع", "t,I,s" },
				{ "إحدى", "I,h,d,AA" },
				{ "اثنتا", "I,T,n,A,t,AA" },
				{ "ثلاثة", "T,A,l,A,T,A" },
				{ "أربعة", "A,r,b,A,A" },
				{ "خمسة", "h,A,m,s,A" },
				{ "ستة", "s,I,t,t,A" },
				{ "سبعة", "s,A,b,A" },
				{ "ثمانية", "T,A,m,A,n,i,A" },
				{ "تسعة", "t,I,s,A" },
				{ "عشرة", "A,S,A,r,A" },
				{ "أحد", "A,h,A,d" },
				{ "اثنا", "I,T,n,A" },
				{ "عشر", "A,S,A,r" },
				{ "عشرون", "I,S,r,u,n" },
				{ "ثلاثون", "T,A,l,A,T,u,n" },
				{ "أربعون", "A,r,b,A,u,n" },
				{ "خمسون", "h,A,m,s,u,n" },
				{ "ستون", "s,I,t,t,u,n" },
				{ "سبعون", "s,A,b,u,n" },
				{ "ثمانون", "T,A,m,A,n,u,n" },
				{ "تسعون", "t,I,s,u,n" },
				{ "مئة", "m,i,A" },
				{ "مئتان", "m,i,t,A,n" },
				{ "ألف", "A,l,f" },
				{ "ألفان", "A,l,f,A,n" },
				{ "آلاف", "AA,l,AA,f" },
				{ "ثلاثمئة", "T,A,l,AA,T,m,i,A" },
				{ "أربعمئة", "A,r,b,A,m,i,A" },
				{ "خمسمئة", "x,A,m,s,m,i,A" },
				{ "ستمئة", "s,I,t,t,m,i,A" },
				{ "سبعمئة", "s,A,b,m,i,A" },
				{ "ثمانمئة", "T,A,m,AA,n,m,i,A" },
				{ "تسعمئة", "t,I,s,m,i,A" },
				{ "مليون", "m,I,l,j,uu,n" },
				{ "مليونان", "m,I,l,j,uu,n,AA,n" },
				{ "ملايين", "m,A,l,AA,j,ii,n" },
				{ "مليار", "m,I,l,j,AA,r" },
				{ "ملياران", "m,I,l,j,AA,r,AA,n" },
				{ "مليارات", "m,I,l,j,AA,r,AA,t" },
				{ "مئتا", "m,i,t,AA" },
				{ "مئة\u0650", "m,i,A,t" },
				{ "ثلاثمئة\u0650", "T,A,l,AA,T,m,i,A,t" },
				{ "أربعمئة\u0650", "A,r,b,A,m,i,A,t" },
				{ "خمسمئة\u0650", "x,A,m,s,m,i,A,t" },
				{ "ستمئة\u0650", "s,I,t,t,m,i,A,t" },
				{ "سبعمئة\u0650", "s,A,b,m,i,A,t" },
				{ "ثمانمئة\u0650", "T,A,m,AA,n,m,i,A,t" },
				{ "تسعمئة\u0650", "t,I,s,m,i,A,t" },
				{ "و", "w,A" }
			},
			rules = new PhonemeRule[0]
		};
	}

	private static void NumberWordsArabicBeforeScale(List<string> _words)
	{
		if (_words.Count != 0)
		{
			string text = _words[_words.Count - 1];
			if (text == "مئتان")
			{
				_words[_words.Count - 1] = "مئتا";
			}
			if (text.EndsWith("مئة", StringComparison.Ordinal))
			{
				_words[_words.Count - 1] = text + "\u0650";
			}
		}
	}

	private static List<string> NumberWordsArabic(int _value)
	{
		string[] array = new string[10] { "صفر", "واحد", "اثنان", "ثلاثة", "أربعة", "خمسة", "ستة", "سبعة", "ثمانية", "تسعة" };
		string[] array2 = new string[8] { "عشرون", "ثلاثون", "أربعون", "خمسون", "ستون", "سبعون", "ثمانون", "تسعون" };
		List<string> list = new List<string>();
		if (_value == 0)
		{
			return new List<string> { array[0] };
		}
		if (_value >= 1000000)
		{
			int num = ((_value >= 1000000000) ? 1000000000 : 1000000);
			int num2 = _value / num;
			if (num2 > 2)
			{
				list.AddRange(NumberWordsArabic(num2));
			}
			NumberWordsArabicBeforeScale(list);
			object item;
			if (num != 1000000000)
			{
				switch (num2)
				{
				default:
					item = "مليون";
					break;
				case 3:
				case 4:
				case 5:
				case 6:
				case 7:
				case 8:
				case 9:
				case 10:
					item = "ملايين";
					break;
				case 2:
					item = "مليونان";
					break;
				}
			}
			else
			{
				switch (num2)
				{
				default:
					item = "مليار";
					break;
				case 3:
				case 4:
				case 5:
				case 6:
				case 7:
				case 8:
				case 9:
				case 10:
					item = "مليارات";
					break;
				case 2:
					item = "ملياران";
					break;
				}
			}
			list.Add((string)item);
			_value %= num;
			if (_value > 0)
			{
				list.Add("و");
				list.AddRange(NumberWordsArabic(_value));
			}
			return list;
		}
		if (_value >= 1000)
		{
			if (_value / 1000 == 2)
			{
				list.Add("ألفان");
			}
			else
			{
				if (_value / 1000 > 2)
				{
					list.AddRange(NumberWordsArabic(_value / 1000));
				}
				NumberWordsArabicBeforeScale(list);
				list.Add((_value / 1000 >= 3 && _value / 1000 <= 10) ? "آلاف" : "ألف");
			}
			_value %= 1000;
			if (_value > 0)
			{
				list.Add("و");
			}
		}
		if (_value >= 100)
		{
			if (_value / 100 == 2)
			{
				list.Add("مئتان");
			}
			else
			{
				string[] array3 = new string[9] { "مئة", "مئتان", "ثلاثمئة", "أربعمئة", "خمسمئة", "ستمئة", "سبعمئة", "ثمانمئة", "تسعمئة" };
				list.Add(array3[_value / 100 - 1]);
			}
			_value %= 100;
			if (_value > 0)
			{
				list.Add("و");
			}
		}
		if (_value >= 20)
		{
			if (_value % 10 > 0)
			{
				list.Add(array[_value % 10]);
				list.Add("و");
			}
			list.Add(array2[_value / 10 - 2]);
			_value = 0;
		}
		else if (_value >= 11)
		{
			string item2 = array[_value - 10];
			if (_value == 11)
			{
				item2 = "أحد";
			}
			if (_value == 12)
			{
				item2 = "اثنا";
			}
			list.Add(item2);
			list.Add("عشر");
			_value = 0;
		}
		else if (_value == 10)
		{
			list.Add("عشرة");
			_value = 0;
		}
		if (_value > 0)
		{
			list.Add(array[_value]);
		}
		return list;
	}
}
