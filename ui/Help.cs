using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ScreenTree {
partial class Dashboard {
 DateTime readingUntil;
 string Meaning(string key){
    switch(key){
     case "App use":case "App time":case "In focus":
       return English?"Time counts toward the app in front. Other open apps do not earn extra time.":
       "जिस ऐप में आप काम कर रहे हैं, समय उसी में जुड़ता है। पीछे खुले ऐप अलग से नहीं गिने जाते।";
     case "Screen on":return English?"Recorded time with the display on, including inactive time and time on the lock screen.":
       "स्क्रीन चालू रहने का दर्ज समय। इसमें ऐप का इस्तेमाल, निष्क्रिय समय और स्क्रीन चालू रहते हुए लॉक का समय भी शामिल है।";
     case "Inactive Time":case "Mark inactive after (minutes)":
       return English?"After "+db.Number("idle",5)+" minutes without input, time since your last input moves here. Supported playback and apps with an exception still count toward app time.":
       db.Number("idle",5)+" मिनट तक माउस या कीबोर्ड इस्तेमाल न करने पर आख़िरी इनपुट से बीता समय यहाँ जुड़ता है। अगर सामने चल रहे वीडियो को Windows पहचानता है, तो वह समय ऐप में गिना जाता है।";
     case "PC Locked":return English?"Windows was locked with the display on. Once the screen turned off, the time counted as Display off.":
       "Windows लॉक था और स्क्रीन चालू थी। स्क्रीन बंद होने के बाद का समय Display off में दिखता है।";
     case "Display off":return English?"The screen was off. The computer may still have been running.":
       "स्क्रीन बंद थी। इस दौरान कंप्यूटर चालू रह सकता है।";
     case "Paused":return English?"Recording was paused. App and website names were not saved.":
       "रिकॉर्डिंग रोकी गई थी। इस दौरान ऐप या वेबसाइट के नाम सेव नहीं हुए।";
     case "Excluded":return English?"You excluded this app. Its time is left out of app totals.":
       "आपने इस ऐप को रिपोर्ट से बाहर रखा है। इसका समय ऐप के कुल इस्तेमाल में नहीं जुड़ता।";
     case "Excluded / paused":return English?"Time spent with tracking paused or using apps you excluded.":
       "रिकॉर्डिंग रोकने और रिपोर्ट से बाहर रखे ऐप में बीता कुल समय।";
     case "PC on":return English?"Time the PC was awake, including inactivity, lock and display off. Sleep is shown separately.":
       "पीसी चालू था। इसमें लॉक, निष्क्रिय समय और डिस्प्ले बंद रहने का समय शामिल है। स्लीप अलग दिखती है।";
     case "PC off":return English?"Estimated time from a Windows shutdown to the next startup.":
       "Windows के शटडाउन और अगले बूट के बीच पीसी बंद रहने का अनुमानित समय।";
     case "Sleep":return English?"Time the PC spent asleep or hibernating. This is excluded from app usage.":
       "पीसी स्लीप या हाइबरनेशन में था। यह समय ऐप के इस्तेमाल में नहीं गिना जाता।";
     case "Unknown":return English?(page==7?"There is not enough evidence to tell whether the PC was on or off.":"ScreenTree could not identify the app or screen state during this period."):
       page==7?"इस दौरान पीसी चालू था या बंद, इसकी पुष्टि के लिए पर्याप्त रिकॉर्ड नहीं मिले।":"रिकॉर्डर इस दौरान ऐप या स्क्रीन की स्थिति पहचान नहीं सका।";
     case "No recording":return English?"No record covers this period. Check PC Activity for power events.":
       "इस अवधि का कोई रिकॉर्ड नहीं मिला। पीसी की स्थिति के लिए PC Activity देखें।";
     case "First activity":return English?"When you first used an app on this date.":
       "इस दिन किसी ऐप में काम शुरू करने का पहला दर्ज समय।";
     case "Last activity":return English?"The most recent recorded end of app use on this date.":
       "इस दिन ऐप के इस्तेमाल का सबसे हाल का दर्ज समय।";
     case "App switches":return English?"Direct moves from one app to another. Switching windows within the same app does not count.":
       "आपने सीधे एक ऐप से दूसरे ऐप पर कितनी बार स्विच किया। एक ही ऐप की विंडो बदलना इसमें नहीं गिना जाता।";
     case "Longest session":return English?"The longest uninterrupted stretch in one app on this date.":
       "चुने हुए दिन एक ही ऐप को लगातार इस्तेमाल करने का सबसे लंबा समय।";
     case "Recording starts":return English?"How many times ScreenTree started recording, including restarts after updates.":
       "ScreenTree का रिकॉर्डर कितनी बार शुरू हुआ। अपडेट के बाद दोबारा शुरू होना भी इसमें गिना जाता है।";
     case "Selected day":return English?"Total time in this app on the selected date. Each uninterrupted visit counts as a session.":
       "चुने हुए दिन इस ऐप में बिताया कुल समय। हर बार लगातार इस्तेमाल को एक सेशन कहते हैं।";
     case "Past 7 days":return English?"Total time in this app over today and the six previous dates, plus how many days you used it.":
       "आज और पिछली छह तारीख़ों में इस ऐप का कुल इस्तेमाल और इस्तेमाल वाले दिनों की संख्या।";
     case "First / last":return English?"When your first session began and when your latest recorded session ended.":
       "इस ऐप का पहला सेशन कब शुरू हुआ और आख़िरी सेशन कब तक दर्ज हुआ।";
     case "7-day app time":return English?"Total time spent using apps today and on the six previous dates.":
       "आज और पिछली छह तारीख़ों में सभी ऐप का कुल सक्रिय समय।";
     case "Daily average":return English?"Total app time divided by the number of days with records.":
       "कुल ऐप समय को उन दिनों की संख्या से बाँटा गया है जिनका रिकॉर्ड मिला।";
     case "Apps used":return English?"Different apps used in seven days. Each app counts once, even if opened many times.":
       "सात दिनों में इस्तेमाल किए गए अलग-अलग ऐप की संख्या। बार-बार खोला गया ऐप एक बार गिना जाता है।";
     case "Boots  /  shutdowns  /  restarts":return English?"How often Windows started, shut down or restarted on the selected date.":
       "चुने हुए दिन पीसी कितनी बार शुरू हुआ, बंद हुआ और रीस्टार्ट हुआ।";
     case "First boot  /  last shutdown":return English?"First startup and latest shutdown on this date. A dash means no event was recorded.":
       "दिन में पहली बार पीसी शुरू होने और आख़िरी बार बंद होने का दर्ज समय। डैश का मतलब है कि घटना दर्ज नहीं हुई।";
     case "Open apps":case "Hide open apps":return English?"Show or hide other open windows. Keeping an app open in the background adds no app time.":
       "अभी खुली दूसरी ऐप विंडो देखें या छिपाएँ। केवल खुला रहने से ऐप का समय नहीं बढ़ता।";
     case "Keep counting without input while in focus (reading or games)":return English?"Count time while this app is in front, even without input. Useful for reading and games.":
       "यह ऐप सामने रहे तो बिना माउस या कीबोर्ड के भी समय जुड़ता रहेगा। पढ़ने या गेम खेलने के लिए उपयोगी है।";
     case "Count supported media playback while the player is in front":return English?"Keep counting when Windows detects media playing in the foreground app, even without input.":
       "सामने चल रहे वीडियो या ऑडियो को Windows पहचानता है तो बिना इनपुट के भी ऐप का समय जुड़ता रहेगा।";
     case "Start recording at Windows sign-in":return English?"Start the recorder automatically when you sign in to Windows.":
       "Windows में साइन इन करते ही रिकॉर्डर अपने आप शुरू होगा।";
     case "Minimize this app during focus sessions":return English?"During a focus session, this app will minimize when brought to the front.":
       "फ़ोकस सेशन में यह ऐप सामने लाने पर उसकी विंडो अपने आप छोटी हो जाएगी।";
     case "Exclude this app from future reports":return English?"Stop saving this app’s name and usage in future reports. Existing history stays intact.":
       "आगे से इस ऐप का नाम और इस्तेमाल रिपोर्ट में नहीं जुड़ेंगे। पुराने रिकॉर्ड बने रहेंगे।";
     case "Minimize apps after reaching their daily limits":return English?"Minimize apps when their daily time limit is reached. They stay open.":
       "समय सीमा पूरी होने पर ऐप की विंडो मिनिमाइज़ होगी। ऐप बंद नहीं होगा।";
     case "Category":return English?"Choose the group this app belongs to in the weekly report.":
       "साप्ताहिक रिपोर्ट में इस ऐप को किस समूह में दिखाना है।";
     case "Daily limit in minutes":return English?"Set a daily time limit for this app. Enter 0 to remove it.":
       "इस ऐप के लिए रोज़ की सीमा। शून्य रखने पर सीमा हट जाएगी।";
     case "Session length in minutes":return English?"How long you want focus mode to last.":
       "फ़ोकस मोड कितनी देर तक चालू रहेगा।";
     case "Daily screen time goal":return English?"Get a reminder when total app time reaches this daily goal.":
       "दिन का कुल ऐप समय इस लक्ष्य तक पहुँचने पर सूचना मिलेगी।";
     case "Break reminder":return English?"Minutes of app use between reminders to take a break.":
       "कितने मिनट ऐप इस्तेमाल करने के बाद ब्रेक की याद दिलानी है।";
     case "Eye rest reminder":return English?"Minutes of app use between reminders to rest your eyes.":
       "कितने मिनट ऐप इस्तेमाल करने के बाद आँखों को आराम देने की याद दिलानी है।";
     case "Bedtime reminder":return English?"Choose a daily reminder to wind down. Leave it blank to turn it off.":
       "रोज़ किस समय काम समेटने की याद दिलानी है। खाली छोड़ने पर सूचना बंद रहेगी।";
     case "Export CSV":return English?"Save your recorded history in a table you can open in Excel.":
       "रिकॉर्ड को ऐसी फ़ाइल में सेव करें जिसे Excel में खोल सकते हैं।";
     case "Back up JSON":return English?"Save a copy of sessions and events that you can restore in ScreenTree.":
       "सेशन और घटनाओं की कॉपी बनाएँ जिसे बाद में ScreenTree में वापस ला सकते हैं।";
     case "Restore JSON":return English?"Replace current history with records from the backup that fall within the last seven days.":
       "बैकअप से पिछले सात दिनों के रिकॉर्ड वापस लाने पर मौजूदा हिस्ट्री बदल जाएगी।";
     case "Delete all history":return English?"Erase all recorded sessions and events. Your settings will stay in place.":
       "सभी रिकॉर्ड किए गए सेशन और घटनाएँ मिटेंगी। आपकी सेटिंग्स बनी रहेंगी।";
     default:return "";
    }
 }
 void Hint(FrameworkElement element,string key,string detail="",string explanation=null){
    if(!ShowTips)return;
    var meaning=explanation??Meaning(key);
    if(meaning=="")return;
    var panel=element as Panel;
    if(panel!=null&&panel.Background==null)panel.Background=Brushes.Transparent;
    var title=key+(detail==""?"":"  ·  "+detail);
    var existing=element.ToolTip as TextBlock;
    if(existing!=null){existing.Text=title+"\n"+meaning;return;}
    element.ToolTip=new TextBlock{Text=title+"\n"+meaning,MaxWidth=330,TextWrapping=TextWrapping.Wrap,
       FontFamily=new FontFamily("Segoe UI, Nirmala UI"),FontSize=14,LineHeight=22};
    ToolTipService.SetShowDuration(element,10000);
    element.ToolTipOpening+=(s,e)=>readingUntil=DateTime.UtcNow.AddSeconds(10);
    element.ToolTipClosing+=(s,e)=>readingUntil=DateTime.MinValue;
 }
}
}
