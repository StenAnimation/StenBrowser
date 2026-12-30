package ru.stenanimation.stenbrowser;

import android.text.TextUtils;

import java.util.List;

public final class StartPage {
    private static final String MARK_SVG =
            "<path d=\"M 62,6 L 53,20 H 25 L 55,29 Q 62,31 58,38 L 50,51 Q 46,58 38,58 H 1 L 10,44 H 39 L 9,35 Q 2,33 6,26 L 14,13 Q 18,6 26,6 Z\" fill=\"#20201D\"/>";

    private static final String WORDMARK_PATH =
            "M51 18 L37.5 21 C36 15 32 12 25 12 C19 12 15.5 14.7 15.5 18.5 C15.5 22.5 18.4 24 28.5 26.5 C44.5 30 52 35 52 47 C52 60.5 40.5 68 25.5 68 C11.5 68 2 61 0 48 L13.8 45 C15 52 20 55 27 55 C34 55 37 52.5 37 48.5 C37 44 33.5 42.3 23 40 C9 37 1 32 1 20 C1 7 11.3 0 25.7 0 C39.7 0 48.5 6 51 18 Z M62 6H76V18H89V30H76V49Q76 57 89 54V66Q62 72 62 51V30H54V18H62Z M142 46H106C107 53 112 56.5 118.5 56.5 Q126 56.5 130 50.8 L141 56 Q134 68 118 68 C102 68 91.5 58 91.5 42 C91.5 27 102.5 16.6 117 16.6 C134 16.6 144 28 142 46 Z M106 37H128 Q126.5 28 117 28 Q108.5 28 106 37Z M148 18H162V24 Q167 16.5 177.2 16.5 C190 16.5 196 24.8 196 37V66.5H181.5V39 C181.5 32 178.4 29.5 172.7 29.5 C166.5 29.5 162.5 33.8 162.5 40V66.5H148Z M205 1.5 H233.5 C246.5 1.5 254 7.8 254 18 C254 25 250 29.8 244 31.8 C251.8 33.5 257 39.2 257 47.5 C257 59.5 248.2 66.5 234.5 66.5 H205 Z M219.5 13 V27.5 H231 C236.5 27.5 239.8 24.8 239.8 20.2 C239.8 15.6 236.5 13 231 13 Z M219.5 38.5 V55 H232.5 C238.5 55 242.3 52 242.3 46.7 C242.3 41.5 238.5 38.5 232.5 38.5 Z M263 18 H277 V25.5 C279.4 19.8 283.8 16.6 289.8 16.6 C291.2 16.6 292.4 16.8 293.2 17.1 V30.8 C292 30.4 290.6 30.2 289 30.2 C281.8 30.2 277.5 34.5 277.5 42.5 V66.5 H263 Z M320.5 16.6 C336.2 16.6 346 27.2 346 42.3 C346 57.4 336.2 68 320.5 68 C304.8 68 295 57.4 295 42.3 C295 27.2 304.8 16.6 320.5 16.6 Z M320.5 28.2 C313.2 28.2 309.5 33.8 309.5 42.3 C309.5 50.8 313.2 56.4 320.5 56.4 C327.8 56.4 331.5 50.8 331.5 42.3 C331.5 33.8 327.8 28.2 320.5 28.2 Z M349 18 H364 L370.8 48 L378.2 18 H391.8 L399.2 48 L406 18 H421 L407 66.5 H392.2 L385 37.5 L377.8 66.5 H363 Z M465.5 30.2 L453.2 32.8 C452.4 28.8 449.5 26.8 444.8 26.8 C440.6 26.8 438 28.6 438 31.3 C438 34 440.2 35.1 446.8 36.4 C459.5 38.9 466.5 42.7 466.5 51.8 C466.5 62.2 457.8 68 445.5 68 C433.6 68 425.8 63 424 53.5 L436.5 50.7 C437.5 55.2 440.8 57.5 446 57.5 C450.6 57.5 453.2 55.6 453.2 52.8 C453.2 49.9 450.7 48.7 443.6 47.2 C431.8 44.8 425.1 40.9 425.1 32 C425.1 22.4 433.2 16.6 444.9 16.6 C456 16.6 463.4 21.2 465.5 30.2 Z M521 46 H485 C486 53 491 56.5 497.5 56.5 Q505 56.5 509 50.8 L520 56 Q513 68 497 68 C481 68 470.5 58 470.5 42 C470.5 27 481.5 16.6 496 16.6 C513 16.6 523 28 521 46 Z M485 37 H507 Q505.5 28 496 28 Q487.5 28 485 37 Z M527 18 H541 V25.5 C543.4 19.8 547.8 16.6 553.8 16.6 C555.2 16.6 556.4 16.8 557.2 17.1 V30.8 C556 30.4 554.6 30.2 553 30.2 C545.8 30.2 541.5 34.5 541.5 42.5 V66.5 H527 Z";

    private static final String[] ENGINE_KINDS = { "google", "ya", "duck", "bing", "brave" };

    public static String build(boolean dark, boolean isPrivate, int accent, String lang, int engineIndex,
                               int wallpaperMode, int wallpaperDim, String customWallDataUrl, List<AppData.LinkItem> pins) {
        String ac = String.format("#%06X", (0xFFFFFF & accent));
        String acInk = String.format("#%06X", (0xFFFFFF & AppData.contrastOn(accent)));
        int wMode = isPrivate ? 2 : wallpaperMode;
        if (wMode == 3 && (customWallDataUrl == null || customWallDataUrl.isEmpty())) wMode = 0;
        boolean darkWall = isPrivate || wMode >= 2 || (wMode == 0 && dark);
        String barBg = dark ? "#282A25" : "#FFFFFF";
        String barInk = dark ? "#F3F1E8" : "#20201D";
        String barMuted = dark ? "#8E8D85" : "#73736E";
        String barBorder = dark ? "#3A3D36" : "#FFFFFF";
        String wmFill = darkWall ? ac : "#20201D";
        String clockColor = (wMode == 1) ? "#20201D" : "#FFFFFF";
        String dateColor = (wMode == 1) ? "#33332E" : "#F3F1E8";
        String labelShadow = (wMode == 1) ? "none" : "0 1px 6px rgba(0,0,0,0.68)";
        String clockShadow = (wMode == 1) ? "none" : "0 2px 10px rgba(0,0,0,0.68)";
        String labelColor = (wMode == 1) ? "#20201D" : "#FFFFFF";
        int effDim = (wMode == 0 && dark) ? Math.max(34, wallpaperDim) : wallpaperDim;
        String dimAlpha = String.format(java.util.Locale.US, "%.2f", Math.min(210, effDim * 2.55) / 255.0);
        String scrim = (wMode == 0 || wMode >= 3)
                ? "rgba(18,19,16," + dimAlpha + ")"
                : "rgba(0,0,0,0)";
        String engineKind = ENGINE_KINDS[AppData.clamp(engineIndex, 0, ENGINE_KINDS.length - 1)];

        String searchHint = esc(AppData.Loc.t(lang, "home_search_hint"));
        String addLabel = esc(AppData.Loc.t(lang, "add_short"));
        String openFileLabel = esc(AppData.Loc.t(lang, "open_file"));
        String customizeLabel = esc(AppData.Loc.t(lang, "customize"));

        StringBuilder pinsHtml = new StringBuilder();
        if (!isPrivate) {
            for (AppData.LinkItem p : pins) {
                String kind = AppData.siteKindFor(p.url);
                String name = p.title.isEmpty() ? AppData.hostOf(p.url) : p.title;
                pinsHtml.append("<a class='pin' href='").append(esc(p.url)).append("'>")
                        .append("<div class='disc'>").append(siteSvg(kind, name, dark, 28)).append("</div>")
                        .append("<span>").append(esc(name)).append("</span></a>");
            }
            if (pins.size() < 12) {
                pinsHtml.append("<button class='pin' type='button' onclick='window.StenBridge&&window.StenBridge.addPin()'>")
                        .append("<div class='disc add'>")
                        .append("<svg width='24' height='24' viewBox='0 0 24 24' fill='none' stroke='").append(dark ? "#F3F1E8" : "#20201D")
                        .append("' stroke-width='2' stroke-linecap='round'><path d='M12 5V19M5 12H19'/></svg>")
                        .append("</div><span>").append(addLabel).append("</span></button>");
            }
        }

        String bodyBg;
        if (wMode == 1) {
            bodyBg = "background:linear-gradient(153deg,#FFF5CA 0%,#FFCE3B 100%);";
        } else if (wMode == 2) {
            bodyBg = "background:linear-gradient(163deg,#373935 0%,#171916 100%);";
        } else if (wMode == 4) {
            bodyBg = "background:linear-gradient(180deg,#1d123de0,#432267b3 50%,#160f32dd),url('valley.jpg') center bottom / cover no-repeat;";
        } else if (wMode == 5) {
            bodyBg = "background:radial-gradient(ellipse at 80% 15%,#27d8a575,transparent 45%),linear-gradient(155deg,#061737ee,#0e5566ba 53%,#04142deb),url('valley.jpg') center bottom / cover no-repeat;";
        } else if (wMode == 3) {
            bodyBg = "background:#1C1E17 url('" + customWallDataUrl + "') center center / cover no-repeat;";
        } else {
            bodyBg = "background:#1C1E17 url('valley.jpg') center bottom / cover no-repeat;";
        }

        String centerExtra = isPrivate
                ? "<div class='priv'><svg width='20' height='20' viewBox='0 0 24 24' fill='none' stroke='" + ac + "' stroke-width='2'><path d='M12 3L19.5 6V12Q19.5 18 12 21Q4.5 18 4.5 12V6Z'/></svg><span>" + esc(AppData.Loc.t(lang, "private_tab")) + "</span></div><div class='priv-sub'>" + esc(AppData.Loc.t(lang, "private_hint")) + "</div>"
                : "<div class='grid'>" + pinsHtml + "</div>";

        String customizeBtn = isPrivate ? "" :
                "<button class='pill' type='button' onclick='window.StenBridge&&window.StenBridge.openSettings()'>" +
                "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><path d='M4 20L5 15.5L15.5 5L19 8.5L8.5 19Z'/></svg>" +
                "<span>" + customizeLabel + "</span></button>";

        String locale = "ru".equals(lang) ? "ru-RU" : ("uk".equals(lang) ? "uk-UA" : ("kk".equals(lang) ? "kk-KZ" : ("de".equals(lang) ? "de-DE" : "en-US")));

        return "<!doctype html><html><head><meta charset='utf-8'>" +
                "<meta name='viewport' content='width=device-width,initial-scale=1,maximum-scale=1,user-scalable=no'>" +
                "<style>" +
                "@font-face{font-family:'Onest';src:url('fonts/Onest-Regular.ttf') format('truetype');font-weight:400;font-style:normal;font-display:swap;}" +
                "@font-face{font-family:'Onest';src:url('fonts/Onest-Medium.ttf') format('truetype');font-weight:500;font-style:normal;font-display:swap;}" +
                "@font-face{font-family:'Onest';src:url('fonts/Onest-SemiBold.ttf') format('truetype');font-weight:600;font-style:normal;font-display:swap;}" +
                "@font-face{font-family:'Onest';src:url('fonts/Onest-Bold.ttf') format('truetype');font-weight:700;font-style:normal;font-display:swap;}" +
                "*{box-sizing:border-box;-webkit-tap-highlight-color:transparent;}" +
                "html,body{margin:0;padding:0;width:100%;height:100%;overflow-x:hidden;font-family:'Onest',system-ui,-apple-system,'Segoe UI',sans-serif;}" +
                "body{position:relative;min-height:100vh;" + bodyBg + "color:#FFFFFF;}" +
                ".scrim{position:fixed;inset:0;background:" + scrim + ";pointer-events:none;}" +
                ".wrap{position:relative;z-index:1;min-height:100vh;padding:0 22px 104px;display:flex;flex-direction:column;align-items:center;justify-content:center;}" +
                ".brand{display:flex;align-items:center;gap:15px;margin-bottom:30px;filter:drop-shadow(0 3px 10px rgba(0,0,0,0.22));}" +
                ".brand-mark{width:64px;height:64px;flex:0 0 auto;}" +
                ".brand-word{height:50px;width:auto;max-width:70vw;}" +
                ".search{width:100%;max-width:680px;height:62px;display:flex;align-items:center;background:" + barBg + ";border:1.5px solid " + barBorder + ";border-radius:999px;padding:0 8px 0 12px;box-shadow:0 10px 28px rgba(0,0,0," + (dark ? "0.40" : "0.16") + ");margin-bottom:30px;}" +
                ".search:focus-within{border-color:" + ac + ";}" +
                ".eng{display:flex;align-items:center;gap:6px;background:transparent;border:0;padding:9px 10px;border-radius:999px;cursor:pointer;flex:0 0 auto;}" +
                ".eng:active{background:rgba(128,128,128,0.16);}" +
                ".search input{flex:1;min-width:0;background:transparent;border:0;outline:0;color:" + barInk + ";font-size:17px;font-family:inherit;padding:6px 8px;}" +
                ".search input::placeholder{color:" + barMuted + ";}" +
                ".go{width:46px;height:46px;border-radius:50%;border:0;background:" + ac + ";color:" + acInk + ";display:grid;place-items:center;flex:0 0 auto;cursor:pointer;}" +
                ".go:active{transform:scale(0.95);}" +
                ".grid{width:100%;max-width:660px;display:flex;flex-wrap:wrap;justify-content:center;gap:18px 14px;}" +
                ".pin{width:92px;display:flex;flex-direction:column;align-items:center;gap:9px;text-decoration:none;background:transparent;border:0;padding:0;cursor:pointer;font-family:inherit;}" +
                ".disc{width:62px;height:62px;border-radius:50%;background:" + (dark ? "#282A25" : "#FFFFFF") + ";display:grid;place-items:center;box-shadow:0 4px 14px rgba(0,0,0," + (dark ? "0.35" : "0.14") + ");transition:transform .12s;}" +
                ".disc svg{width:32px;height:32px;}" +
                ".disc.add{background:" + (dark ? "rgba(40,42,37,0.88)" : "rgba(255,255,255,0.82)") + ";}" +
                ".disc.add svg{width:28px;height:28px;}" +
                ".pin:active .disc{transform:scale(0.93);}" +
                ".pin span{font-size:13.5px;font-weight:500;color:" + labelColor + ";text-shadow:" + labelShadow + ";max-width:90px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;}" +
                ".priv{display:flex;align-items:center;gap:8px;font-size:17px;font-weight:600;color:#F3F1E8;margin-top:6px;}" +
                ".priv-sub{font-size:14px;color:#CFCFC7;margin-top:6px;text-align:center;}" +
                ".clock{position:fixed;left:28px;bottom:24px;z-index:2;text-shadow:" + clockShadow + ";pointer-events:none;}" +
                ".clock .t{font-size:44px;font-weight:600;line-height:1.05;color:" + clockColor + ";letter-spacing:-0.5px;}" +
                ".clock .d{font-size:15px;font-weight:500;color:" + dateColor + ";margin-top:3px;}" +
                ".actions{position:fixed;right:24px;bottom:24px;z-index:2;display:flex;gap:10px;}" +
                ".pill{display:flex;align-items:center;gap:8px;height:42px;padding:0 18px;border-radius:999px;border:0;background:rgba(35,36,33,0.78);color:#FFFFFF;font-size:14px;font-weight:600;font-family:inherit;cursor:pointer;backdrop-filter:blur(6px);}" +
                ".pill:active{background:rgba(35,36,33,0.94);}" +
                "@media (max-width:650px){" +
                ".wrap{justify-content:flex-start;padding:12vh 20px 124px;}" +
                ".brand{margin-bottom:28px;gap:12px;}" +
                ".brand-mark{width:54px;height:54px;}" +
                ".brand-word{height:40px;max-width:68vw;}" +
                ".search{height:60px;padding:0 8px 0 10px;margin-bottom:32px;}" +
                ".search input{font-size:16.5px;}" +
                ".go{width:44px;height:44px;}" +
                ".grid{display:grid;grid-template-columns:repeat(3,1fr);gap:24px 12px;max-width:360px;justify-items:center;}" +
                ".pin{width:100%;gap:10px;}" +
                ".disc{width:64px;height:64px;}" +
                ".disc svg{width:34px;height:34px;}" +
                ".pin span{font-size:14px;max-width:102px;}" +
                ".clock{left:20px;bottom:20px;}" +
                ".clock .t{font-size:40px;}" +
                ".clock .d{font-size:14.5px;}" +
                ".actions{right:18px;bottom:20px;}" +
                ".pill{height:42px;padding:0 16px;font-size:14px;}" +
                ".pill.file-pill{display:none;}" +
                "}" +
                "</style></head><body>" +
                "<div class='scrim'></div>" +
                "<div class='wrap'>" +
                "<div class='brand'>" +
                "<svg class='brand-mark' viewBox='0 0 40 40'><rect width='40' height='40' rx='9' fill='" + ac + "'/>" +
                "<svg x='4.6' y='4.6' width='30.8' height='30.8' viewBox='0 0 64 64'>" + MARK_SVG + "</svg></svg>" +
                "<svg class='brand-word' viewBox='0 0 558 68'><path d='" + WORDMARK_PATH + "' fill='" + wmFill + "' fill-rule='evenodd'/></svg>" +
                "</div>" +
                "<form class='search' onsubmit='var v=document.getElementById(\"q\").value.trim();if(v&&window.StenBridge){window.StenBridge.navigate(v);}return false;'>" +
                "<button class='eng' type='button' onclick='window.StenBridge&&window.StenBridge.pickEngine()'>" +
                siteSvg(engineKind, "", dark, 22) +
                "<svg width='12' height='12' viewBox='0 0 24 24' fill='none' stroke='" + barMuted + "' stroke-width='2.5' stroke-linecap='round'><path d='M6 9L12 15L18 9'/></svg>" +
                "</button>" +
                "<input id='q' type='text' placeholder='" + searchHint + "' autocomplete='off'>" +
                "<button class='go' type='submit'>" +
                "<svg width='21' height='21' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2.3' stroke-linecap='round' stroke-linejoin='round'><path d='M4 12H20M13 5L20 12L13 19'/></svg>" +
                "</button></form>" +
                centerExtra +
                "</div>" +
                "<div class='clock'><div class='t' id='ct'></div><div class='d' id='cd'></div></div>" +
                "<div class='actions'>" +
                "<button class='pill file-pill' type='button' onclick='window.StenBridge&&window.StenBridge.openFile()'>" +
                "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><path d='M3 7A2 2 0 0 1 5 5H9L11 7H19A2 2 0 0 1 21 9V17A2 2 0 0 1 19 19H5A2 2 0 0 1 3 17Z'/></svg>" +
                "<span>" + openFileLabel + "</span></button>" +
                customizeBtn +
                "</div>" +
                "<script>" +
                "function tick(){try{var n=new Date();" +
                "var hh=String(n.getHours()).padStart(2,'0'),mm=String(n.getMinutes()).padStart(2,'0');" +
                "document.getElementById('ct').textContent=hh+':'+mm;" +
                "var d=n.toLocaleDateString('" + locale + "',{weekday:'long',day:'numeric',month:'long'});" +
                "document.getElementById('cd').textContent=d.charAt(0).toUpperCase()+d.slice(1);}catch(e){}}" +
                "tick();setInterval(tick,15000);" +
                "</script>" +
                "</body></html>";
    }

    /** Real brand SVGs ported verbatim from PC src/Start.cs */
    private static String siteSvg(String kind, String name, boolean dark, int size) {
        String s = "width='" + size + "' height='" + size + "' viewBox='0 0 24 24'";
        switch (kind) {
            case "google":
                return "<svg " + s + ">" +
                        "<path fill='#4285F4' d='M23.5 12.2Q23.5 11 23.3 10H12V14.5H18.4Q18 16.7 16 18.1L19.8 21Q23.5 17.6 23.5 12.2'/>" +
                        "<path fill='#34A853' d='M12 24Q16.9 24 19.8 21L16 18.1Q14.5 19.2 12 19.2Q7 19.1 5.2 14.3L1.15 17.3Q4.7 24 12 24'/>" +
                        "<path fill='#FBBC05' d='M5.2 14.3Q4.4 12 5.2 9.7L1.15 6.7Q-1.2 12 1.15 17.3Z'/>" +
                        "<path fill='#EA4335' d='M12 4.8Q14.9 4.8 17 6.8L20.6 3.3Q17 0 12 0Q4.7 0 1.15 6.7L5.2 9.7Q7 4.8 12 4.8'/></svg>";
            case "youtube":
                return "<svg " + s + ">" +
                        "<path fill='#FF0033' d='M1 6Q2 3.6 5 3.6Q12 3.2 19 3.6Q23 3.6 23.6 7.1Q24.4 12 23.6 17Q23 20.2 19 20.4Q12 20.8 5 20.4Q1 20.2 .4 17Q-.5 10 1 6Z'/>" +
                        "<path fill='#FFFFFF' d='M9.6 8.4L16.2 12L9.6 15.6Z'/></svg>";
            case "ya":
                return "<svg " + s + "><path fill='#F13419' d='M18.6 1H12.8Q4.2 1 4.2 8.5Q4.2 12.7 8.9 15.5L3.7 23H8.6L14.1 14.7C10 12.3 8.5 11.1 8.5 8.2Q8.5 4.5 12.8 4.5H14.5V23H18.6Z'/></svg>";
            case "vk":
                return "<svg " + s + "><rect width='24' height='24' rx='7' fill='#0077FF'/>" +
                        "<path fill='#FFFFFF' d='M1.9 6.3H5.1Q5.3 13 9.9 14.6V6.3H13V11Q16.1 10.2 17.7 6.3H21Q20.1 10 16.3 12.2Q20 13.2 22 18H18.3Q16.5 14.5 13 14V18Q2.7 18 1.9 6.3Z'/></svg>";
            case "tg":
                return "<svg " + s + "><circle cx='12' cy='12' r='12' fill='#27A8E9'/>" +
                        "<path fill='#FFFFFF' d='M4 11L18.3 5.6Q19.5 5.2 19.2 6.9L17 18Q16.7 19.4 15.3 18.6L10.5 15.1Q9.6 14.5 10.5 13.6L16 8.6Q16.2 8.3 15.7 8.5L8.1 13.1Q7.6 13.4 6.7 13.1L3.7 12.2Q2.6 11.9 4 11Z'/></svg>";
            case "github":
                return "<svg " + s + "><path fill='" + (dark ? "#F3F1E8" : "#1E1F23") + "' d='M12 .3C5.4 .3 0 5.7 0 12.3C0 17.6 3.4 22 8.2 23.6Q9.1 23.8 9 23V20.6C5 21.6 5 18.7 3.5 17.8Q2.3 16.8 3.8 17C6 17.3 5.4 20.3 9 19Q9.1 17.9 9.9 17.3C5.9 16.9 4.5 15.2 4.5 11.6Q4.5 9.5 6 8Q5.5 6.5 6.1 4.9Q7.4 4.7 9.5 6Q12 5.3 14.7 6Q16.7 4.7 18 4.9Q18.6 6.6 18 8Q19.6 9.5 19.5 11.7Q19.5 16.9 14.1 17.4Q15 18.2 15 19.6V23Q15 23.9 16 23.5C20.8 21.8 24 17.4 24 12.3C24 5.7 18.6 .3 12 .3Z'/></svg>";
            case "duck":
                return "<svg " + s + "><circle cx='12' cy='12' r='12' fill='#DE5833'/><text x='12' y='17' text-anchor='middle' fill='#FFF' font-size='14' font-weight='800' font-family='sans-serif'>D</text></svg>";
            case "bing":
                return "<svg " + s + "><rect width='24' height='24' rx='6' fill='#008373'/><text x='12' y='17' text-anchor='middle' fill='#FFF' font-size='14' font-weight='800' font-family='sans-serif'>B</text></svg>";
            case "brave":
                return "<svg " + s + "><circle cx='12' cy='12' r='12' fill='#FB542B'/><text x='12' y='17' text-anchor='middle' fill='#FFF' font-size='14' font-weight='800' font-family='sans-serif'>B</text></svg>";
            default:
                String letter = (name == null || name.isEmpty()) ? "•" : name.substring(0, 1).toUpperCase();
                return "<span style='font-size:19px;font-weight:800;color:" + (dark ? "#F3F1E8" : "#20201D") + ";'>" + esc(letter) + "</span>";
        }
    }

    private static String esc(String s) {
        if (s == null) return "";
        return TextUtils.htmlEncode(s).replace("'", "&#39;");
    }
}
