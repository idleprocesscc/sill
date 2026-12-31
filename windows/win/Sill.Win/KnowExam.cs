namespace Sill;

public static partial class Know
{
  public static List<string> Exam()
  {
    var r = new List<string>();
    static string Show(string s) => s.Replace("\n", "\\n");
    static string Dump(Dictionary<string, string> d) =>
      string.Join("; ", d.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + "=" + k.Value));

    string Check(Dictionary<string, string> d, string want)
    {
      var bad = new List<string>();
      foreach (var w in want.Split(';', StringSplitOptions.RemoveEmptyEntries))
      {
        if (w.StartsWith("!"))
        {
          if (d.ContainsKey(w.Substring(1))) bad.Add(w);
        }
        else
        {
          int i = w.IndexOf('=');
          var k = w.Substring(0, i);
          var v = w.Substring(i + 1);
          if (!d.TryGetValue(k, out var got) || got != v) bad.Add(w + " (got " + (d.TryGetValue(k, out var g2) ? g2 : "none") + ")");
        }
      }
      return string.Join("; ", bad);
    }
    void P(string input, string want, bool key = false)
    {
      var d = Parts(input, key);
      var bad = Check(d, want);
      r.Add((bad.Length == 0 ? "PASS  " : "FAIL  ") + "「" + Show(input) + "」 -> " + Dump(d) + (bad.Length == 0 ? "" : "   (want " + bad + ")"));
    }
    void E(string input, params string[] wants)
    {
      var l = Each(input, false);
      var bad = new List<string>();
      if (l.Count != wants.Length) bad.Add("count " + wants.Length + " got " + l.Count);
      else for (int i = 0; i < l.Count; i++)
        {
          var b = Check(l[i], wants[i]);
          if (b.Length > 0) bad.Add("#" + i + " " + b);
        }
      r.Add((bad.Count == 0 ? "PASS  " : "FAIL  ") + "Each「" + Show(input) + "」 -> " + string.Join(" || ", l.Select(Dump)) + (bad.Count == 0 ? "" : "   (want " + string.Join(" | ", bad) + ")"));
    }
    void F(string own, string before, string want, string group = "")
    {
      var got = Field(own, before, group);
      r.Add((got == want ? "PASS  " : "FAIL  ") + "Field「" + own + "」「" + before + "」" + (group.Length > 0 ? "「" + group + "」" : "") + " -> " + got + (got == want ? "" : "   (want " + want + ")"));
    }
    void Bo(string name, bool got, bool want) => r.Add((got == want ? "PASS  " : "FAIL  ") + name + " -> " + got + (got == want ? "" : "   (want " + want + ")"));

    P("小橙子 13800000000 海边省灯塔市礁石区浪花路 7 号",
      "姓名=小橙子;手机号=13800000000;省=海边省;市=灯塔市;区=礁石区;详细地址=浪花路 7 号;地址=海边省灯塔市礁石区浪花路 7 号");
    P("王芳 13700001234 上海市浦东新区世纪大道100号", "姓名=王芳;手机号=13700001234;市=上海市;区=浦东新区;详细地址=世纪大道100号");
    P("广东省广州市天河区体育西路1号 陈小明 13512345678", "姓名=陈小明;手机号=13512345678;省=广东省;市=广州市;区=天河区;详细地址=体育西路1号");
    P("张伟，13800138000，江苏省南京市鼓楼区中山路18号3栋501室", "姓名=张伟;手机号=13800138000;省=江苏省;市=南京市;区=鼓楼区;详细地址=中山路18号3栋501室");
    P("+86 138 0013 8000 王五", "姓名=王五;手机号=13800138000");
    P("我叫李雷，手机15012345678，寄到浙江省杭州市余杭区文一西路969号", "姓名=李雷;手机号=15012345678;市=杭州市;区=余杭区;详细地址=文一西路969号");
    P("李先生 13800000000 上海市静安区南京西路100号", "姓名=李先生;姓=李;手机号=13800000000;区=静安区");
    P("姓名：张三\n电话：13912345678\n地址：广东省深圳市南山区科技园路1号",
      "姓名=张三;姓=张;名=三;手机号=13912345678;省=广东省;市=深圳市;区=南山区;详细地址=科技园路1号;省市区=广东省 深圳市 南山区");
    P("收件人：李四 手机：18600001111 地址：北京市海淀区中关村大街27号", "姓名=李四;手机号=18600001111;市=北京市;区=海淀区;详细地址=中关村大街27号");
    E("寄件人：赵六 13700000000 北京市朝阳区A路1号\n收件人：孙七 13600000000 上海市浦东新区B路2号", "姓名=孙七;手机号=13600000000;市=上海市");
    P("公司：上海某某科技有限公司 联系人：王伟 电话 13812345678", "公司=上海某某科技有限公司;姓名=王伟;手机号=13812345678");
    P("林美玲 0912-345-678 台北市信義區松仁路100號5樓 110", "姓名=林美玲;手机号=0912-345-678;省=台北市;区=信義區;邮编=110;详细地址=松仁路100號5樓;地址=台北市信義區松仁路100號5樓");
    P("收件人：陳小華\n電話：0922333444\n地址：新北市板橋區文化路一段100號", "姓名=陳小華;手机号=0922333444;省=新北市;区=板橋區;详细地址=文化路一段100號");
    P("陳大文 91234567 香港九龍旺角彌敦道123號5樓", "姓名=陳大文;手机号=91234567;地址=香港九龍旺角彌敦道123號5樓;!详细地址");
    P("山田 太郎 〒150-0002 東京都渋谷区渋谷2-24-12 090-1234-5678",
      "姓名=山田 太郎;姓=山田;名=太郎;手机号=090-1234-5678;邮编=150-0002;省=東京都;市=渋谷区;详细地址=渋谷2-24-12;地址=東京都渋谷区渋谷2-24-12");
    P("お名前：山田太郎\nフリガナ：ヤマダタロウ\n電話番号：09012345678\n住所：大阪府大阪市北区梅田1-1-1",
      "姓名=山田太郎;姓=山田;名=太郎;假名=ヤマダタロウ;手机号=09012345678;省=大阪府;市=大阪市北区;详细地址=梅田1-1-1");
    P("김민수 010-1234-5678 서울특별시 강남구 테헤란로 123 4층",
      "姓名=김민수;姓=김;名=민수;手机号=010-1234-5678;省=서울특별시;市=강남구;详细地址=테헤란로 123 4층;地址=서울특별시 강남구 테헤란로 123 4층");
    P("Kiro Smith\n123 Main Street\nSpringfield, IL 62704\nUSA",
      "姓名=Kiro Smith;姓=Smith;名=Kiro;省=IL;市=Springfield;邮编=62704;详细地址=123 Main Street;地址=123 Main Street, Springfield, IL");
    P("Kiro Doe, 456 Oak Ave, Austin, TX 78701, (512) 555-0134", "姓名=Kiro Doe;手机号=(512) 555-0134;省=TX;市=Austin;邮编=78701;详细地址=456 Oak Ave");
    P("Mr James Wilson\n10 Downing Street\nLondon\nSW1A 2AA", "姓名=James Wilson;邮编=SW1A 2AA;市=London;详细地址=10 Downing Street");
    P("Kiro Tremblay, 55 Rue Sainte-Catherine, Montréal, QC H2X 1Y6", "姓名=Kiro Tremblay;省=QC;市=Montréal;邮编=H2X 1Y6;详细地址=55 Rue Sainte-Catherine");
    P("Kiro Brown, 12 George St, Sydney NSW 2000", "姓名=Kiro Brown;省=NSW;市=Sydney;邮编=2000;详细地址=12 George St");
    P("Hans Müller\nHauptstraße 5\n10115 Berlin", "姓名=Hans Müller;姓=Müller;名=Hans;邮编=10115;市=Berlin;详细地址=Hauptstraße 5;地址=Hauptstraße 5, Berlin");
    P("Marie Dupont\n12 rue de la Paix\n75002 Paris", "姓名=Marie Dupont;邮编=75002;市=Paris;详细地址=12 rue de la Paix");
    P("Tan Wei Ming\n10 Anson Road #12-01\nSingapore 079903", "姓名=Tan Wei Ming;邮编=079903;详细地址=10 Anson Road #12-01");
    P("姓名：Alice Johnson\nPhone: +1 415-555-2671\nAddress: 1 Market St, San Francisco, CA 94105",
      "姓名=Alice Johnson;姓=Johnson;名=Alice;手机号=+1 415-555-2671;省=CA;市=San Francisco;邮编=94105;详细地址=1 Market St");
    P("身份证 11010519491231002X", "身份证=11010519491231002X");
    P("110105194912310023", "!身份证;单号=110105194912310023");
    P("身份证 110105194912310023", "身份证=110105194912310023");
    P("卡号 4111111111111111", "银行卡=4111111111111111");
    P("4111 1111 1111 1111", "银行卡=4111 1111 1111 1111");
    P("4111 1111 1111 1111", "银行卡=4111111111111111", true);
    P("11010519491231002X", "身份证=11010519491231002X", true);
    P("sk-abcdefghijklmnopqrstuvwxyz123456", "key=sk-abcdefghijklmnopqrstuvwxyz123456", true);
    P("请联系 alice.smith@example.co.uk 谢谢", "邮箱=alice.smith@example.co.uk");
    P("2024年5月6日 下午3点开会", "日期=2024年5月6日");
    P("2024-05-06", "日期=2024-05-06");
    P("合计 ¥128.50", "金额=128.50");
    P("快递单号 SF1234567890123", "单号=SF1234567890123");
    P("【某某】验证码 482916，5分钟内有效", "验证码=482916");
    P("https://github.com/user/repo.git", "网址=https://github.com/user/repo.git;仓库=user/repo");
    P("localhost:8080", "端口=8080");
    P("8080", "验证码=8080;端口=8080");
    P("服务器 192.168.1.10 端口 22", "IP=192.168.1.10;端口=22");
    P("航班 CA1234 明天", "班次=CA1234");
    P("车牌 京A12345", "车牌=京A12345");
    P("13800138000", "手机号=13800138000;!单号");
    E("张三 13800000001 北京市朝阳区建国路88号\n\n李四 13900000002 上海市徐汇区漕溪北路1号",
      "姓名=张三;手机号=13800000001;区=朝阳区", "姓名=李四;手机号=13900000002;区=徐汇区");
    E("王小明 13811112222 广东省深圳市南山区科技园1号\n赵丽 13933334444 浙江省杭州市西湖区文三路2号",
      "姓名=王小明;手机号=13811112222;区=南山区", "姓名=赵丽;手机号=13933334444;区=西湖区");
    E("张三 13800000001 北京市朝阳区建国路88号; 李四 13900000002 上海市徐汇区漕溪北路1号",
      "姓名=张三;区=朝阳区", "姓名=李四;区=徐汇区");
    E("张三\n13800000001\n北京市朝阳区建国路88号\n李四\n13900000002\n上海市徐汇区漕溪北路1号",
      "姓名=张三;手机号=13800000001;区=朝阳区", "姓名=李四;手机号=13900000002;区=徐汇区");
    E("姓名：张三\n电话：13912345678\n地址：广东省深圳市南山区科技园路1号", "姓名=张三;手机号=13912345678;区=南山区");
    F("姓名", "", "姓名");
    F("手机号码", "", "手机号");
    F("电子邮箱", "", "邮箱");
    F("收货地址", "", "地址");
    F("Address line 1", "", "地址");
    F("Address line 2", "", "");
    F("Email", "", "邮箱");
    F("Phone number", "", "手机号");
    F("ZIP / Postal code", "", "邮编");
    F("City", "", "市");
    F("State / Province", "", "省");
    F("省份", "", "省");
    F("身份证号", "", "身份证");
    F("Full name", "", "姓名");
    F("First name", "", "名");
    F("Last name", "", "姓");
    F("Name", "", "姓名");
    F("Company", "", "公司");
    F("Street address", "", "地址");
    F("お名前", "", "姓名");
    F("電話番号", "", "手机号");
    F("郵便番号", "", "邮编");
    F("住所", "", "地址");
    F("メールアドレス", "", "邮箱");
    F("확인", "받는 분 주소", "姓名");
    F("确认", "收货地址", "地址");
    F("Password", "", "");
    F("密码", "", "");
    F("", "密码", "");
    F("Search", "", "");
    F("验证码", "", "") ;
    F("Verification code", "", "") ;
    F("Gift card number", "", "");
    F("Emergency contact phone", "", "紧急电话");
    F("电话", "", "紧急电话", "紧急联系人");
    F("电话", "", "手机号");
    F("姓名", "", "紧急联系人", "紧急联系人");
    F("手机验证码", "", "");
    F("Mobile", "Enter OTP", "");
    F("Sender name", "", "");
    F("Name", "收件人 from name", "");
    F("Web address", "", "网址");
    F("住所 (2)", "", "");
    F("Name *", "", "姓名");
    {
      var g = new Legend();
      g.Head("紧急联系人");
      Bo("Legend heading emergency: 姓名", g.Box("姓名") == "紧急联系人", true);
      Bo("Legend heading emergency: 电话 is not 手机号", g.Box("电话") == "紧急电话", true);
      g = new Legend();
      g.Head("紧急联系人");
      Bo("Legend heading emergency: lone 电话", g.Box("电话") == "紧急电话", true);
      g = new Legend();
      Bo("Legend no heading: 电话", g.Box("电话") == "手机号", true);
      g = new Legend();
      g.Head("寄件人信息");
      Bo("Legend sender heading: 姓名 not filled", g.Box("姓名") == "", true);
      g = new Legend();
      g.Text("紧急联系人");
      g.Text("请填写");
      Bo("Legend text then small hint", g.Box("电话") == "紧急电话" || g.Box("电话") == "手机号", true);
      g = new Legend();
      g.Head("紧急联系人");
      g.Box("姓名");
      Bo("Legend: emergency 手机号 after 姓名 without own text", g.Box("手机") == "紧急电话", true);
      g = new Legend();
      g.Head("紧急联系人");
      Bo("Legend: 本人手机 inside emergency group falls back", g.Box("你的邮箱") == "邮箱" || g.Box("你的邮箱") == "", true);
    }
    P("Name: Kiro Smith Jr.\nPhone: 13800000000", "姓名=Kiro Smith");
    F("Max tokens", "", "");
    F("API Key", "", "key");
    P("就诊卡号：4111 1111 1111 1111", "!银行卡");
    P("病历号 4111111111111111", "!银行卡");
    P("学号：4111111111111111", "!银行卡");
    P("校园卡 4111 1111 1111 1111", "!银行卡");
    P("4111 1111 1111 1111 会员卡", "!银行卡");
    P("Member ID 4111111111111111", "!银行卡");
    P("卡号：4111 1111 1111 1111", "银行卡=4111 1111 1111 1111");
    Bo("Secret(pass: x)", Secret("pass: Xk9mP2qL"), true);
    Bo("Secret(密码：x)", Secret("密码：abc12345"), true);
    Bo("Secret(密码 x)", Secret("密码 abc12345"), true);
    Bo("Secret(mixed-class token)", Secret("aB3$kLm9xQ"), true);
    Bo("Secret(boarding pass)", Secret("boarding pass: AB1234"), false);
    Bo("Secret(pass the salt)", Secret("pass the salt please"), false);
    Bo("Secret(url)", Secret("https://example.com/a1B2c3$d4E5"), false);
    Bo("Secret(each: card in recipient part)", Secret("寄件人：赵六 13700000000 北京市朝阳区A路1号\n收件人：孙七 13600000000 上海市浦东新区B路2号 卡号 4111 1111 1111 1111"), true);
    E("寄件人 赵六 13700000000 北京市朝阳区A路1号 收件人 孙七 13600000000 上海市浦东新区B路2号", "姓名=孙七;手机号=13600000000;市=上海市;!手机号=13700000000");
    E("【收件人】孙七 13600000000 上海市浦东新区B路2号\n【寄件人】赵六 13700000000 北京市朝阳区A路1号", "姓名=孙七;手机号=13600000000;市=上海市");
    E("Sender: 赵六 13700000000 北京市朝阳区A路1号\nTo: 孙七 13600000000 上海市浦东新区B路2号", "姓名=孙七;手机号=13600000000;市=上海市");
    E("寄件人：赵六 13700000000 北京市朝阳区A路1号", "手机号=13700000000;市=北京市");
    P("姓名：张三\n电话：13800000000\n紧急联系人：王芳\n紧急电话：13900001111\n关系：母亲",
      "姓名=张三;手机号=13800000000;紧急联系人=王芳;紧急电话=13900001111;紧急关系=母亲");
    P("张三 13800000000 北京市海淀区中关村大街27号 紧急联系人：王芳 13900001111（母亲）",
      "姓名=张三;手机号=13800000000;紧急联系人=王芳;紧急电话=13900001111;紧急关系=母亲");
    P("姓名：张三\n电话：13800000000\n地址：北京市海淀区中关村大街27号", "姓名=张三;手机号=13800000000;!紧急联系人;!紧急电话;!紧急关系");
    P("紧急联系人：王芳 13900001111", "紧急联系人=王芳;紧急电话=13900001111;!姓名;!手机号");
    F("紧急联系人姓名", "", "紧急联系人");
    F("紧急联系人电话", "", "紧急电话");
    F("紧急联系人关系", "", "紧急关系");
    F("与本人关系", "", "紧急关系");
    F("Emergency contact", "", "紧急联系人");
    F("Emergency contact relationship", "", "紧急关系");
    F("紧急联系人", "", "紧急联系人");
    F("紧急情况说明", "", "");
    F("姓名", "", "紧急联系人", "紧急联系人");
    F("手机号", "", "紧急电话", "紧急联系人");
    F("关系", "", "紧急关系", "紧急联系人");
    F("邮箱", "", "", "紧急联系人");
    F("姓名", "", "姓名");
    F("お名前（姓）", "", "姓");
    F("お名前（名）", "", "名");
    F("氏名 (姓)", "", "姓");
    F("姓（漢字）", "", "姓");
    F("名（全角）", "", "名");
    F("姓", "", "姓");
    F("名", "", "名");
    F("", "姓", "姓");
    F("", "名", "名");
    F("姓（フリガナ）", "", "假名");
    F("お名前", "", "姓名");
    F("お名前（姓）", "お名前", "姓");
    P("お名前（姓）：山田\nお名前（名）：太郎", "姓=山田;名=太郎");
    Bo("IdCard(valid)", IdCard("11010519491231002X"), true);
    Bo("IdCard(lowercase x)", IdCard("11010519491231002x"), true);
    Bo("IdCard(bad checksum)", IdCard("110105194912310023"), false);
    Bo("Bank(Luhn ok, spaced)", Bank("4111 1111 1111 1111"), true);
    Bo("Bank(Luhn bad)", Bank("4111111111111112"), false);
    Bo("Bank(starts with 1)", Bank("1234567812345670"), false);
    Bo("Spaced(dashes)", Spaced("4111-1111-1111-1111"), true);
    Bo("Spaced(Luhn bad)", Spaced("1234 5678 9012 3456"), false);
    Bo("Secret(id)", Secret("11010519491231002X"), true);
    Bo("Secret(card in text)", Secret("卡号 4111 1111 1111 1111"), true);
    Bo("Secret(plain bank)", Secret("4111111111111111"), true);
    Bo("Secret(bad luhn)", Secret("4111111111111112"), false);
    Bo("Secret(order no)", Secret("订单 20240506123456"), false);
    Bo("Secret(hello)", Secret("hello"), false);
    Bo("Hit(case-insensitive)", Hit("Hello", "^hello$"), true);
    return r;
  }
}
