using System;
using Kook.Rest;
using Xunit;

namespace Kook;

[Trait("Category", "Unit")]
public class CardJsonTests
{
    [Fact]
    public void ParseChatVoiceCard()
    {
        // language=json
        const string json = """
            [{
                "type": "card", "theme": "invisible", "color": "", "size": "lg", "expand": false,
                "modules": [
                    {
                        "type": "voice", "media_id": 558391205, "duration": 5, "is_chat_voice": 1,
                        "title": "", "src": "https://voice.kookapp.cn/voice/example.mp3",
                        "external": true, "size": 16320, "canDownload": true, "elements": []
                    },
                    {
                        "type": "context",
                        "elements": [{"type": "plain-text", "emoji": true, "content": "当前版本暂不支持语音条，请升级后查看", "elements": []}]
                    }
                ]
            }]
            """;

        ICard card = Assert.Single(MessageHelper.ParseCards(json));
        Assert.Collection(card.Modules,
            module =>
            {
                VoiceModule voice = Assert.IsType<VoiceModule>(module);
                Assert.Equal(ModuleType.Voice, voice.Type);
                Assert.Equal(558391205UL, voice.MediaId);
                Assert.Equal(TimeSpan.FromSeconds(5), voice.Duration);
                Assert.True(voice.IsChatVoice);
                Assert.True(voice.External);
                Assert.True(voice.CanDownload);
            },
            module => Assert.IsType<ContextModule>(module));

        Attachment attachment = Assert.Single(MessageHelper.ParseAttachments([card]));
        Assert.Equal(AttachmentType.Audio, attachment.Type);
        Assert.Equal("https://voice.kookapp.cn/voice/example.mp3", attachment.Url);
        Assert.Equal(16320, attachment.Size);
        Assert.Equal(TimeSpan.FromSeconds(5), attachment.Duration);
    }

    [Fact]
    public void ToJsonAndParseEquals()
    {
        DateTimeOffset now = DateTimeOffset.Now;
        DateTimeOffset nowWithoutMilliseconds = new(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, TimeSpan.Zero);
        CardBuilder source = new CardBuilder()
            .WithSize(CardSize.Large)
            .AddModule(new HeaderModuleBuilder().WithText("This is header"))
            .AddModule(new DividerModuleBuilder())
            .AddModule(new SectionModuleBuilder().WithText("**This** *is* ~~kmarkdown~~", true))
            .AddModule(new SectionModuleBuilder()
                .WithText(new ParagraphStructBuilder()
                    .WithColumnCount(2)
                    .AddField(new PlainTextElementBuilder().WithContent("多列文本测试"))
                    .AddField(new KMarkdownElementBuilder().WithContent("**昵称**\n白给Doc"))
                    .AddField(new KMarkdownElementBuilder().WithContent("**在线时间**\n9:00-21:00"))
                    .AddField(new KMarkdownElementBuilder().WithContent("**服务器**\n吐槽中心")))
                .WithAccessory(new ImageElementBuilder()
                    .WithSource("https://img.kaiheila.cn/assets/2021-01/7kr4FkWpLV0ku0ku.jpeg")
                    .WithSize(ImageSize.Small))
                .WithMode(SectionAccessoryMode.Right))
            .AddModule(new SectionModuleBuilder()
                .WithText(new PlainTextElementBuilder().WithContent("您是否认为\"开黑啦\"是最好的语音软件？"))
                .WithAccessory(new ButtonElementBuilder().WithTheme(ButtonTheme.Primary).WithText("完全同意", false))
                .WithMode(SectionAccessoryMode.Right))
            .AddModule(new ContainerModuleBuilder()
                .AddElement(new ImageElementBuilder().WithSource("https://img.kaiheila.cn/assets/2021-01/7kr4FkWpLV0ku0ku.jpeg")))
            .AddModule(new ImageGroupModuleBuilder()
                .AddElement(new ImageElementBuilder().WithSource("https://img.kaiheila.cn/assets/2021-01/pWsmcLsPJq08c08c.jpeg"))
                .AddElement(new ImageElementBuilder().WithSource("https://img.kaiheila.cn/assets/2021-01/YIfHfnvxaV0dw0dw.jpg")))
            .AddModule(new ContextModuleBuilder()
                .AddElement(new PlainTextElementBuilder().WithContent("开黑啦气氛组，等你一起来搞事情"))
                .AddElement(new ImageElementBuilder().WithSource("https://img.kaiheila.cn/assets/2021-01/7kr4FkWpLV0ku0ku.jpeg"))
                .AddElement(new ImageElementBuilder().WithSource("https://img.kaiheila.cn/assets/2021-01/7kr4FkWpLV0ku0ku.jpeg"))
                .AddElement(new ImageElementBuilder().WithSource("https://img.kaiheila.cn/assets/2021-01/7kr4FkWpLV0ku0ku.jpeg")))
            .AddModule(new ActionGroupModuleBuilder()
                .AddElement(new ButtonElementBuilder().WithTheme(ButtonTheme.Primary).WithText("确定").WithValue("ok"))
                .AddElement(new ButtonElementBuilder().WithTheme(ButtonTheme.Danger).WithText("取消").WithValue("cancel")))
            .AddModule(new FileModuleBuilder()
                .WithSource("https://img.kaiheila.cn/attachments/2021-01/21/600972b5d0d31.txt")
                .WithTitle("开黑啦介绍.txt"))
            .AddModule(new AudioModuleBuilder()
                .WithSource("https://img.kaiheila.cn/attachments/2021-01/21/600975671b9ab.mp3")
                .WithTitle("命运交响曲")
                .WithCover("https://img.kaiheila.cn/assets/2021-01/rcdqa8fAOO0hs0mc.jpg"))
            .AddModule(new VideoModuleBuilder()
                .WithSource("https://img.kaiheila.cn/attachments/2021-01/20/6008127e8c8de.mp4")
                .WithTitle("有本事别笑"))
            .AddModule(new DividerModuleBuilder())
            .AddModule(new CountdownModuleBuilder().WithMode(CountdownMode.Day).WithEndTime(nowWithoutMilliseconds.AddMinutes(1)))
            .AddModule(new CountdownModuleBuilder().WithMode(CountdownMode.Hour).WithEndTime(nowWithoutMilliseconds.AddMinutes(1)))
            .AddModule(new CountdownModuleBuilder().WithMode(CountdownMode.Second).WithEndTime(nowWithoutMilliseconds.AddMinutes(2))
                .WithStartTime(nowWithoutMilliseconds.AddMinutes(1)));
        string json = source.ToJsonString();
        ICardBuilder parsed = CardJsonExtension.ParseSingle(json);
        Assert.Equivalent(source, parsed);
    }
}
