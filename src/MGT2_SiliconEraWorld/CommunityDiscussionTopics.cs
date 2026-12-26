using System;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OpinionEngine
    {
        private static string[][] DiscussionTopic(CommunityPost post)
        {
            string key = DiscussionKey(post);
            if (key == "classic.ask") return petitionDiscussion;
            if (key == "revive.hit" || key.StartsWith("revive.start",StringComparison.Ordinal)) return comebackDiscussion;
            if (key == "ip.adapt.release" || key == "ip.adapt.hit") return screeningDiscussion;
            if (key == "classic.done") return classicDoneDiscussion;
            if (key == "classic.missed") return classicMissedDiscussion;
            if (key == "revive.fail") return reviveFailDiscussion;
            if (key == "ip.adapt.miss") return adaptMissDiscussion;
            if (key == "egg.find") return eggDiscussion;
            if (key.StartsWith("event.0.", StringComparison.Ordinal)) return viralDiscussion;
            if (key.StartsWith("event.1.", StringComparison.Ordinal)) return poachDiscussion;
            if (key.StartsWith("event.2.", StringComparison.Ordinal)) return antiDiscussion;
            if (key.StartsWith("event.3.", StringComparison.Ordinal)) return leakDiscussion;
            if (key.StartsWith("event.4.", StringComparison.Ordinal) || key.StartsWith("patent.", StringComparison.Ordinal)) return patentDiscussion;
            if (key.StartsWith("event.5.", StringComparison.Ordinal)) return tauntDiscussion;
            if (key.StartsWith("event.6.", StringComparison.Ordinal)) return retroDiscussion;
            if (key.StartsWith("event.7.", StringComparison.Ordinal)) return indieDiscussion;
            if (key.StartsWith("parent.", StringComparison.Ordinal)) return ownershipDiscussion;
            if (key.StartsWith("stock.", StringComparison.Ordinal) || key.StartsWith("invest.", StringComparison.Ordinal) || key == "forbes") return financeDiscussion;
            if (key == "ai.ethics" || key == "ai.controversy") return policyDiscussion;
            if (key == "ai.contract") return contractDiscussion;
            if (key == "ip.brand" || key.StartsWith("hardware.", StringComparison.Ordinal)) return hardwareDiscussion;
            if (key.StartsWith("store.", StringComparison.Ordinal)) return storeDiscussion;
            if (key.StartsWith("creator.", StringComparison.Ordinal)) return creatorsDiscussion;
            if (key.StartsWith("award.", StringComparison.Ordinal)) return awardsDiscussion;
            if (key == "ip.cross" || key == "ip.reject" || key == "legacy.crossover") return crossoverDiscussion;
            if (key == "legacy.story" || key == "launch.cult" || key == "launch.backlash") return storyDiscussion;
            if (key.StartsWith("dlc.", StringComparison.Ordinal)) return launchDiscussion;
            if (key.StartsWith("launch.", StringComparison.Ordinal) || key.StartsWith("crowdfunding.", StringComparison.Ordinal)) return launchDiscussion;
            if (key == "legacy.patent") return patentDiscussion;
            if (key == "legacy.award") return awardsDiscussion;
            if (key == "legacy.launch") return launchDiscussion;
            return genericDiscussion;
        }

        internal static string DiscussionKey(CommunityPost post)
        {
            return string.IsNullOrEmpty(post.OpinionAction) ? LegacyThreadKey(post) : post.OpinionAction;
        }

        private static string[] TopicDiscussionLines(CommunityPost post, bool zh)
        {
            if (CommerceIndex(post.OpinionAction) >= 0)
                return CommerceReplies(post.OpinionAction, post.Kind == PostKind.InvestorForum, zh);
            string[][] topic = DiscussionTopic(post);
            string key = DiscussionKey(post);
            string[] lines = (string[])topic[zh ? 0 : 1].Clone();
            switch (key)
            {
                case "event.2.0":
                    lines[0] = zh ? "愿意在听证会上提开放互通是好事，希望接下来把支持范围讲明白。"
                        : "Glad the studio raised interoperability at the hearing. Now spell out what it would cover.";
                    lines[1] = zh ? "说支持互通挺容易，得有人把平台接入的条件列出来。"
                        : "Backing interoperability is easy to say. Somebody needs to publish the terms for platform access.";
                    break;
                case "event.2.2":
                    lines[0] = zh ? "工作室还没回应，我打算去翻听证的公开记录。"
                        : "The studio hasn't responded. I'm going to look for the public hearing record.";
                    lines[1] = zh ? "拖着不回应只会让大家越猜越多，希望有个公开说明的时间。"
                        : "Silence gives rumors room to grow. I'd like a date for a public statement.";
                    break;
                case "event.2.1":
                    lines[0] = zh ? "请律师把听证材料理清楚也好，最好能公开说明工作室的立场。"
                        : "Having counsel organize the hearing evidence makes sense. A public account of the studio's position would help.";
                    break;
                case "event.4.3":
                    lines[0] = zh ? "临时禁令具体卡住哪几个功能？先别把受限制的范围往外传大了。"
                        : "Which features are covered by the temporary injunction? Let's keep its actual scope straight.";
                    break;
                case "launch.delay":
                    lines[0] = zh ? "改期我可以等，想知道新日期有多确定，原定的内容还会不会齐。"
                        : "I can wait through a delay. I'd like to know how firm the new date is and whether the original scope still holds.";
                    break;
                case "launch.disk":
                    lines[0] = zh ? "我想看实际安装体积，尤其是安装过程中最多需要留多少空间。"
                        : "I'd like the actual installed size and the peak free space needed during installation.";
                    break;
                case "launch.port":
                    lines[0] = zh ? "这次移植进了新平台，希望有人分别测测读档、手柄和画面设置。"
                        : "Now that the port is on a new platform, I'd love separate checks for saves, controller support and graphics settings.";
                    break;
                case "dlc.hit":
                case "dlc.flop":
                    lines[0] = zh ? "联动 DLC 评分出来了，比起总分我想知道它跟本体的内容接得顺不顺。"
                        : "The crossover DLC has a score now. I care more about how its content fits into the base game.";
                    break;
                case "crowdfunding.release.miss":
                    lines[0] = zh ? "众筹支持者更想看正式版兑现了哪些承诺，缺的内容现在有没有交代。"
                        : "Backers want to know which promises made it into the release and what's happening to the missing content.";
                    break;
                case "ip.reject":
                    lines[0] = zh ? "联动谈崩了先尊重两边的选择，有没有官方说明涉及授权还是排期？"
                        : "Both sides can make that choice. Have they said whether licensing or scheduling ended the talks?";
                    break;
            }
            ApplyTopicDecision(key, lines, zh);
            if (post.Kind == PostKind.InvestorForum)
                lines[3] = InvestorEventAngle(topic, zh, lines[3]);
            return lines;
        }

        private static string InvestorEventAngle(string[][] topic, bool zh, string current)
        {
            if (topic == antiDiscussion)
                return zh ? "我手里还拿着，先看看听证会不会牵动渠道条款和分成，再盘算要不要动。"
                    : "I'm still holding. Show me whether the hearing changes distribution terms or revenue shares before I touch my position.";
            if (topic == patentDiscussion)
                return zh ? "我最怕纠纷拖到项目延期，先盯律师费披露和受影响版本。"
                    : "I'm sweating a project delay. Show me disclosed legal costs and which releases are affected.";
            if (topic == poachDiscussion || topic == ownershipDiscussion || topic == contractDiscussion)
                return zh ? "仓位先不动，我要看项目排期和人力预算能不能同时撑住。"
                    : "I'm sitting on my position until I see whether the staffing budget can support the schedule.";
            if (topic == financeDiscussion || topic == storeDiscussion || topic == hardwareDiscussion)
                return zh ? "我那点仓位还挂着，等实际回款出来再琢磨这波消息值几成。"
                    : "I'm still holding my tiny position. Let me see actual receipts before I put a value on this news.";
            if (topic == indieDiscussion || topic == viralDiscussion || topic == creatorsDiscussion)
                return zh ? "热闹归热闹，我还在算这笔曝光花了多少钱，能带回多少人。" : "Lots of noise, but what did the exposure cost and how many people will it bring in?";
            if (topic == comebackDiscussion || topic == screeningDiscussion || topic == petitionDiscussion || topic == crossoverDiscussion)
                return zh ? "老粉愿意掏钱当然好，我这点持仓还得看授权成本和实际分账。" : "Fans might pay. I'm holding shares and want the licensing costs and the actual split.";
            return current;
        }

        private static readonly string[][] petitionDiscussion =
        {
            new[] { "我也签了，老版本下架后一直有人问去哪儿找。","请愿人数多，能不能先说说重新上架卡在哪？","回复 2L：先把旧版平台和发行信息整理出来吧。","希望再上架时能读以前的存档。","签名和正式承诺还有段距离，先别催发布日期。","回复 4L：我那张旧存档盘总算有机会派上用场了。" },
            new[] { "Signed. People still ask how to get the delisted version.","What's holding up a return to stores?","Reply #2: Let's collect the original platform and publishing details.","I'd love to load my old save if it comes back.","A signature isn't a release date. Give it time.","Reply #4: I might actually need that old save disk again." }
        };
        private static readonly string[][] comebackDiscussion =
        {
            new[] { "老系列又回来了，想看看当年的招牌玩法还留了多少。","重启不必照搬当年那些不方便的操作。","有人能把老版本的玩法变化按年份整理一下吗？","希望没接触过这个系列的人也能上手。","光靠老玩家的回忆可撑不起整个系列。","回复 4L：最好有个不剧透的入门帖。" },
            new[] { "The series is back! How much of the old signature gameplay survived?","A revival doesn't need to keep the awkward controls.","Can someone put together a timeline of gameplay changes?","I hope newcomers can get into it too.","Nostalgia alone can't sustain a series.","Reply #4: A spoiler-free introduction would be great." }
        };
        private static readonly string[][] screeningDiscussion =
        {
            new[] { "终于上映了，等一篇不剧透的观后感。","改编最难的是把原作的互动感搬上银幕。","原作和改编的对照帖记得加剧透提醒。","没玩过原作也能看懂吗？","先别拿原作的口碑替改编打分。","回复 4L：想听听没接触过原作的观众怎么说。" },
            new[] { "It's out! Waiting for a spoiler-free review.","How do you bring the interactive parts to the screen?","Tag spoilers when comparing it with the game.","Will it make sense if I've never played?","Don't judge an adaptation by the game's reputation alone.","Reply #4: I'd love to hear from a viewer new to the series." }
        };
        private static readonly string[][] classicDoneDiscussion =
        {
            new[]
            {
                "请愿名单里有我，看到承诺真的兑现，终于能把旧攻略翻出来了。",
                "老攻略先别照抄，哪些地方变过还得重新找。",
                "回复 2L：我们可以开一个新旧攻略差异帖。",
                "新玩家从今天开始玩也欢迎，有剧透请标着。",
                "当年玩过所以期待高，我想看看哪些地方还留着原版节奏。",
                "回复 4L：我去搬旧帖，新增内容单独放楼里。"
            },
            new[]
            {
                "I signed that petition. Now that they delivered, I'm digging out the old guide.",
                "Hold off on copying old walkthroughs. We need to see what has changed.",
                "Reply #2: Let's start a thread comparing the old and current guides.",
                "New players are welcome. Just mark spoilers in your walkthroughs.",
                "Coming back sets my expectations high. I want to see how much of the old pacing survived.",
                "Reply #4: I'll find the old posts and keep the new material in a separate thread."
            }
        };

        private static readonly string[][] classicMissedDiscussion =
        {
            new[]
            {
                "签名还在呢，这次希望官方给个直接解释。",
                "都已经过了约定期限，再拍个预告可交不了差。",
                "有谁留了当时的承诺原文？我们先把约定日期对一下。",
                "要是计划变了，公告里能把新安排写清楚就还有得谈。",
                "我就问一句，有没有人负责回答请愿者等了多久。",
                "回复 3L：把后续公告也贴进去，让大家按时间顺序看。"
            },
            new[]
            {
                "My name's still on that petition. I'd like a direct explanation from the studio.",
                "The deadline passed. Another teaser wouldn't fulfill the pledge.",
                "Does anyone have the original pledge? Let's check the deadline together.",
                "If plans changed, the studio could still explain the new schedule in an update.",
                "Who at the studio can actually answer the people who signed this?",
                "Reply #3: Include follow-up announcements and put them in date order."
            }
        };

        private static readonly string[][] reviveFailDiscussion =
        {
            new[]
            {
                "等这个系列回来等了好久，这次我想听听工作室怎么回应差评。",
                "玩家在问具体哪里改了，官号要是只贴分数我可不满意。",
                "大家可以列一些新旧版的实际差别，别把记忆当实机。",
                "准备找几条详细的体验，看看问题主要出在哪个环节。",
                "听到经典招牌我就高兴过头了，看来还得回去复习前作。",
                "回复 3L：平台和版本也写一下，免得把个别问题一锅炖。"
            },
            new[]
            {
                "I waited a long time for this series to return. Now I want to hear how the studio addresses the reviews.",
                "Players are asking what changed. Publicizing a score tells me very little.",
                "List the actual differences from the old version instead of reviewing from memory.",
                "I'm looking for detailed play reports so I can see where things went wrong.",
                "I let the old name get me too excited. Time to revisit the original.",
                "Reply #3: List platforms and versions too so we don't lump all issues together."
            }
        };

        private static readonly string[][] adaptMissDiscussion =
        {
            new[]
            {
                "老粉的抱怨集中在哪些地方？我最想看带具体场景的对比。",
                "连没玩过原作的观众也可以说说，看看问题出在改编还是作品本身。",
                "对比请标剧透，还有别把原作里的某条分支说成唯一设定。",
                "打算等长评再看，希望有人能把演员表现和剧本分开聊。",
                "原作名气越大，我越想看改编本身讲得清不清楚。",
                "回复 3L：最好能附原作和影视各自的章节或场景。"
            },
            new[]
            {
                "Which changes are longtime fans upset about? I'd like comparisons that name specific scenes.",
                "People who never played the original can weigh in too. Was the problem the adaptation or the production itself?",
                "Mark spoilers and avoid treating one branch of the game as the only canon.",
                "I'll wait for a longer review that discusses performances and writing separately.",
                "A famous source makes me more curious whether the adaptation tells its story clearly.",
                "Reply #3: Cite the chapters or scenes from both versions if you can."
            }
        };

        private static readonly string[][] eggDiscussion =
        {
            new[]
            {
                "我翻旧存档时也注意到这处细节，截图对照起来挺有意思。",
                "这线索是彩蛋还是素材复用？有没有不同版本的对照？",
                "回复 2L：最好同时发一下存档位置和触发前后的截图。",
                "先别剧透结局，触发步骤和解释分开贴。",
                "论坛里说法都不一样，我想先看看能不能复现。",
                "回复 4L：赞成，单开楼收集线索也方便后面更新。"
            },
            new[]
            {
                "I noticed that detail in an old save too. Comparing screenshots is surprisingly fun.",
                "Is it an Easter egg or reused art? Has anyone compared versions?",
                "Reply #2: Include the save location and screenshots from before and after the trigger.",
                "Please keep the ending out of sight and separate the trigger steps from the explanation.",
                "I'm seeing different theories. Let's check what can actually be reproduced.",
                "Reply #4: A separate thread for collecting clues would make later updates easier."
            }
        };

        private static readonly string[][] storyDiscussion =
        {
            new[]
            {
                "这次叙事敢做取舍，想看看大家第一次玩是怎么理解的。",
                "讨论剧情可以，先给具体一幕和理由，别一上来抢着定性。",
                "整理线索的话请标章节和路线，同一句对白可能出现在不同分支。",
                "先求无剧透版观点，具体结局点开放到楼内折叠。",
                "喜欢题材的人和玩过之后不认同的人都能来聊。",
                "回复 3L：把亲自看到的内容和猜测分开列就好。"
            },
            new[]
            {
                "The story takes some chances. I'm curious how people read it on their first run.",
                "Pick a scene and say what worked or didn't before declaring the whole story a success or failure.",
                "Label your clues with the chapter and route. The same line can appear in different branches.",
                "I'd like a spoiler-free take first. Hide specific endings under a spoiler tag.",
                "There's room to talk whether you loved the premise or came away unconvinced.",
                "Reply #3: A separate list for things you saw and things you're guessing would help."
            }
        };

        private static readonly string[][] viralDiscussion =
        {
            new[]
            {
                "直播一下把人都带进来了，希望社区准备好接新人。",
                "等直播热度过了，再看看还有多少人留下来聊游戏。",
                "最有用的是把那段直播和后续消息整理到一个置顶帖。",
                "刚看完片段，想知道平时玩是不是也有这么多花样。",
                "短视频一火不等于全网都买账，先缓缓。",
                "回复 4L：可以先问老玩家常见问题，别只看剪辑。"
            },
            new[]
            {
                "That stream brought in a crowd. Hope the community is ready for newcomers.",
                "Let's see how many people stick around after the stream hype dies down.",
                "Someone should pin the clip and the follow-up news in one place.",
                "Just saw the clip. Does an ordinary session have that much variety?",
                "A viral clip doesn't speak for the whole audience. Give it a minute.",
                "Reply #4: Try asking the regulars before judging from highlights."
            }
        };

        private static readonly string[][] poachDiscussion =
        {
            new[]
            {
                "如果能留住熟悉项目的人，后面的交接能少折腾。",
                "公开喊话之后还是得看岗位和待遇有没有改善。",
                "最容易漏掉的是工具和流程，交接文档有人补吗？",
                "就想知道维护和开发会不会受人员变动影响。",
                "两家宣传都听够了，从业者自己选去哪儿很正常。",
                "回复 4L：等工作室更新项目进度再判断，先别点名猜谁要走。"
            },
            new[]
            {
                "Keeping the people who know the project would make handovers easier.",
                "Public statements are one thing. I'm watching whether the jobs and pay improve.",
                "Tools and workflows are easy to lose. Is anyone writing up the handover?",
                "I want to know whether the staffing changes affect development and support.",
                "I've heard enough from both companies. People get to choose where they work.",
                "Reply #4: Wait for a project update before guessing who is leaving."
            }
        };

        private static readonly string[][] antiDiscussion =
        {
            new[]
            {
                "工作室出面应对听证了，我想看看他们怎么解释平台规则。",
                "律师到了也得拿材料说话，先等公开记录。",
                "互通如果列进议程，我想看存档、好友和联机分别怎么算。",
                "更关心小工作室进平台时会不会被多加一道门槛。",
                "阵仗再大也只是听证，别把它传成已经出了裁决。",
                "回复 4L：到时拿公开的渠道条款对一遍，看看实际改了什么。"
            },
            new[]
            {
                "The studio is taking part. I want to hear how it explains its platform rules.",
                "Hiring lawyers is only a start. I'll wait for the public record.",
                "If interoperability comes up, I'd like specifics on saves, friends lists and multiplayer.",
                "I'm watching whether smaller studios face extra hurdles getting onto the platform.",
                "It's a hearing. Stop passing it around as a final ruling.",
                "Reply #4: Compare the published distribution terms later and see what actually changes."
            }
        };

        private static readonly string[][] leakDiscussion =
        {
            new[]
            {
                "希望官方能说清哪些内容还在做，传图的版本满天飞。",
                "看到了也先别转，谁知道截出来之前改过几轮。",
                "能标明哪些是旧版本、哪些是实机就有用了。",
                "楼里麻烦标一下剧透，没看过泄露的人还在。",
                "泄露和正式公开的内容我分开看，先等下一次更新。",
                "回复 4L：赞同，整理消息也别把没确认的图当证据。"
            },
            new[]
            {
                "I'd appreciate knowing what's still in development. There are too many screenshots circulating.",
                "Hold off on reposting. Who knows how many revisions happened before that capture?",
                "Labeling old builds and actual gameplay would help clear this up.",
                "Please tag spoilers. Some of us haven't seen the leak.",
                "I'll keep leaked material separate from official updates and wait for the next one.",
                "Reply #4: If you're collecting links, avoid treating unverified images as evidence."
            }
        };

        private static readonly string[][] patentDiscussion =
        {
            new[]
            {
                "希望工作室把纠纷涉及的功能写清楚，我关心手头还能玩什么。",
                "看完标题先等正式文件，诉状里的说法也得核对。",
                "判决、撤诉和临时措施各有范围，追进展时麻烦贴原文。",
                "如果功能真的受影响，工作室能不能列一下版本和日期。",
                "每次有人喊全行业要变天，我都先看看这案子到底管多宽。",
                "回复 4L：维护中的版本也算，别到时候一更新才发现有变化。"
            },
            new[]
            {
                "I'd like the studio to identify the features at issue so I know what still works.",
                "I'll wait for the actual filing. A headline can't tell me which claims hold up.",
                "Rulings, dismissals and temporary orders have different scopes. Link the actual documents.",
                "If a feature is affected, can the studio list the versions and dates?",
                "People say every case changes the industry. I want to know how narrow this one is.",
                "Reply #4: Include releases still getting updates so users aren't caught off guard."
            }
        };

        private static readonly string[][] tauntDiscussion =
        {
            new[]
            {
                "希望这轮隔空喊话过了，双方能聊些玩家真关心的东西。",
                "这架吵第二天就没新内容了，求点实际进展。",
                "两家的原话有链接吗？二手截图总少一句上下文。",
                "有空对线之前能不能先把近期安排说清楚。",
                "两边起哄我都看腻了，别给普通玩家扣站队帽子。",
                "回复 4L：项目组按时更新比谁赢了嘴仗更值得看。"
            },
            new[]
            {
                "I hope both studios get back to talking about things players care about.",
                "Day two of this feud and there's nothing new. I'd like an actual update.",
                "Links to the original statements? Screenshots always cut off the context.",
                "Can they clarify the current schedule before the next round of shouting?",
                "I'm tired of the pile-on from both sides. Players don't have to pick a team.",
                "Reply #4: Updates from the project team matter more than who won the argument."
            }
        };

        private static readonly string[][] retroDiscussion =
        {
            new[]
            {
                "有人愿意把老作品的资料重新拿出来整理，我挺高兴。",
                "有没有照顾没办法去现场、买不了周边的人？",
                "希望公布素材来源，旧海报和手稿我最想看。",
                "想要活动时间和参与方式，免得关注了半天错过。",
                "经典可以纪念，价格和内容还是得摊开看。",
                "回复 4L：有活动资料的话求置顶，后来的新玩家也方便找。"
            },
            new[]
            {
                "I'm glad someone is digging up material from the older games again.",
                "Is there anything for people who can't attend events or buy collectibles?",
                "I'd like to see where the material comes from. Old posters and sketches are my favorites.",
                "Post dates and ways to take part so people don't find out too late.",
                "I'm up for celebrating a classic, depending on what they're asking and offering.",
                "Reply #4: Pin the anniversary information so newcomers can find it too."
            }
        };

        private static readonly string[][] indieDiscussion =
        {
            new[]
            {
                "这届独立游戏节的参展名单比单家工作室的表态更值得关注。",
                "宣传资源容易都流向大项目，我更想知道小团队能露多少脸。",
                "求一个展会日程和完整名单，方便记下感兴趣的团队。",
                "工作室有没有参展是一回事，后续开发动态也想单独看到。",
                "签个合作标签宣传一下很容易，实际提供多少支持再看。",
                "回复 3L：最好把小团队自己的页面也附上，想直接关注。"
            },
            new[]
            {
                "I'm more interested in the showcase lineup than one studio's announcement.",
                "Publicity tends to go to the big projects. How much attention will small teams get?",
                "Can someone post the full schedule and list so I can follow the teams I find?",
                "I'd still like separate development updates on the studio's own projects.",
                "A partnership logo is easy. I'll look for what support people actually get.",
                "Reply #3: Add the small teams' own pages so we can follow them directly."
            }
        };

        private static readonly string[][] ownershipDiscussion =
        {
            new[]
            {
                "要是发行和支持能更稳定，对老玩家是实在的好处。",
                "董事会谈长期规划，玩家只想知道眼前的项目会不会重排。",
                "哪些承诺写进协议了？想把项目和资金分开看。",
                "希望游戏的维护、服务器和发售安排有单独说明。",
                "说资源更多挺容易，看看审批多了几道再说。",
                "回复 4L：特别是还在维护的旧游戏，最好也列在公告里。"
            },
            new[]
            {
                "Stable distribution and support would be a real win for existing players.",
                "The board can talk long-term. I want to know if current projects will be rescheduled.",
                "Which commitments are in the agreement? Funding and project schedules are separate questions.",
                "A clear update on maintenance, servers and release dates would help.",
                "More resources sounds good. I'm curious how many new approvals come with them.",
                "Reply #4: Include older games that are still supported in that announcement."
            }
        };

        private static readonly string[][] financeDiscussion =
        {
            new[]
            {
                "想看看这条财务消息会不会影响工作室已经承诺的更新。",
                "公告的数字先看明白，别只转一张涨跌截图。",
                "有什么数据能区分账面变化和真收到的现金？",
                "希望接下来能说明研发、维护和发行的预算。",
                "榜单和股价每天都能聊，光靠这些支不起项目。",
                "回复 4L：研发预算和项目进度一起看才有意思。"
            },
            new[]
            {
                "I want to see whether this financial news affects updates already promised.",
                "Read the numbers in the announcement before spreading another chart screenshot.",
                "Which figures tell us what changed on paper and what cash actually came in?",
                "I'd like clarity on the budgets for development, support and publishing.",
                "Rankings and share prices are fun to follow. They don't fund projects on their own.",
                "Reply #4: The development budget makes more sense alongside the project schedule."
            }
        };

        private static readonly string[][] policyDiscussion =
        {
            new[]
            {
                "希望公布 AI 用在哪些环节，以后看制作名单也好对照。",
                "方针写得挺完整，署名和授权怎么核实还得补上。",
                "有没有素材来源、人工复核或撤回的具体流程？",
                "等下一次官方说明，我比较关心玩家能不能辨认 AI 内容。",
                "讨论别先扣帽子，光看宣传词很难知道具体做法。",
                "回复 3L：尤其是外包团队和配音演员，能不能查到归属？"
            },
            new[]
            {
                "Tell us where AI is used so we can compare it with the credits later.",
                "The policy sounds detailed. I'd still like to know how credit and permission are verified.",
                "Are there written procedures for sourcing, human review or withdrawal?",
                "I'm waiting for an explanation of how players can identify AI-generated material.",
                "Hold the accusations. Marketing language tells me very little about the workflow.",
                "Reply #3: Especially for contractors and voice actors. Can we check who did what?"
            }
        };

        private static readonly string[][] contractDiscussion =
        {
            new[]
            {
                "要是新业务真能给研发多留点预算，我愿意继续看看。",
                "客户订单都得交付，游戏那边的人手别被两头借走。",
                "算力、技术支持和日常运维，哪些是这次合同的工作？",
                "想知道现有项目的开发里程碑会不会挪。",
                "业务听起来热闹，回款和成本要等数据出来。",
                "回复 4L：对，游戏团队的排期单独更新一次就清楚了。"
            },
            new[]
            {
                "I'll keep watching if this new business can actually help fund development.",
                "Client work needs delivery. I hope they don't double-book the game team.",
                "Is this mostly compute, technical support or ongoing operations?",
                "I'd like to know whether existing development milestones will move.",
                "The contract sounds busy. I'll wait for receipts and cost figures.",
                "Reply #4: A separate update to the game team's schedule would clear this up."
            }
        };

        private static readonly string[][] hardwareDiscussion =
        {
            new[]
            {
                "希望能公布到货和补货安排，这几天经常白跑。",
                "标价看着还行，真有货之前别让我天天刷新。",
                "想看渠道库存怎么更新，最好能区分现货和预订。",
                "有配件或联名版本的话，请把兼容性写清楚。",
                "先等真实到货，有宣传图和有货隔着好几条街。",
                "回复 3L：有地区差异就分别列出来，省得大家互相猜。"
            },
            new[]
            {
                "Please publish stock and restock schedules. I'm tired of checking for nothing.",
                "The listed price looks fine. I'd like something I can actually order.",
                "Show how inventory updates and distinguish in-stock units from preorders.",
                "If there are accessories or branded versions, please spell out compatibility.",
                "I'll wait for actual deliveries. A product image isn't inventory.",
                "Reply #3: Break it down by region if availability differs."
            }
        };

        private static readonly string[][] storeDiscussion =
        {
            new[]
            {
                "希望商店把活动内容和适用范围放在一个地方。",
                "规则藏在好几个页面里，我想先看看退款怎么走。",
                "搜商品和查自己库里的内容能不能各有个入口？",
                "老账号的购买记录和下载权限希望能看清楚。",
                "活动第一天热闹很正常，后续维护体验更值得看。",
                "回复 4L：更新说明顺便写上地区限制和活动截止时间吧。"
            },
            new[]
            {
                "I hope the store puts the offer details and eligibility on one page.",
                "The rules are spread around. I want to find the refund policy first.",
                "Can we get separate ways to search the store and our own libraries?",
                "Please make purchase records and download rights clear for older accounts.",
                "Launch-day crowds are normal. I care about how the store runs afterward.",
                "Reply #4: Include region restrictions and the cutoff date in the update."
            }
        };

        private static readonly string[][] creatorsDiscussion =
        {
            new[]
            {
                "主播或创作者那边的完整内容比二手剪辑有意思。",
                "希望合作关系和给谁发了体验权限都能标出来。",
                "有人存了原始回放吗？前后经过想一起看。",
                "等后续更新，现场效果和长期反馈都值得看。",
                "围观热度很会骗人，多看几个独立来源再说。",
                "回复 3L：可以开个统一索引，片段、回放和官方更新分开放。"
            },
            new[]
            {
                "I'd rather see the creator's full coverage than a secondhand clip.",
                "Please disclose partnerships and who got access.",
                "Does anyone have the original recording? I'd like the surrounding context.",
                "I'll watch for follow-up updates. The live reaction and lasting feedback both matter.",
                "Crowd reactions can mislead. Check a few independent sources.",
                "Reply #3: A single index for clips, recordings and official updates would help."
            }
        };

        private static readonly string[][] awardsDiscussion =
        {
            new[]
            {
                "我想看看具体评选标准，有些比最终名单更值得讨论。",
                "这回评选程序也得公开说清，别留观众在楼里猜。",
                "有没有入围、投票和评审意见的完整记录？",
                "希望评奖方把后续说明放到跟原公告同样醒目的位置。",
                "粉丝投票和评委意见能不一样，别动不动给对方扣帽子。",
                "回复 3L：有公开记录就逐条对，别把几张转图当全貌。"
            },
            new[]
            {
                "I'd like to see the criteria. They're sometimes more interesting than the final list.",
                "Explain how the selection worked so spectators aren't left guessing.",
                "Is there a full record of nominees, votes and judges' notes?",
                "Put the follow-up somewhere as visible as the original awards announcement.",
                "Fans and jurors can disagree without one side being accused of cheating.",
                "Reply #3: Compare the public records carefully. A few screenshots don't tell the whole story."
            }
        };

        private static readonly string[][] crossoverDiscussion =
        {
            new[]
            {
                "我最关心联动里两个系列各自的特色能留多少。",
                "先看合作实际提供了什么，仅贴两边标志我可不满意。",
                "希望明确哪些内容属于联动、哪些还是各自更新。",
                "原来只关注一边，有人愿意介绍另一边的特色吗？",
                "两圈粉丝标准差太多，别急着替对方下结论。",
                "回复 4L：把两边的官方说明放在一起看会更清楚。"
            },
            new[]
            {
                "What matters to me is retaining both series' identities in the crossover.",
                "Show what the collaboration actually adds. Two logos wouldn't satisfy me.",
                "I'd like a clear list of crossover content and separate updates for each series.",
                "I only follow one side. Anyone want to introduce what makes the other series different?",
                "The two fan bases care about different things. Let each speak for itself.",
                "Reply #4: Compare both official announcements and it should be clearer."
            }
        };

        private static readonly string[][] launchDiscussion =
        {
            new[]
            {
                "这次公告里提到的变化，等实际体验的人多了可以集中对一遍。",
                "我想看具体反馈，光看总分和宣传重点有点难判断。",
                "能不能把体验反馈注明平台和版本，方便互相核对？",
                "先看看官方有没有后续说明，特别是哪些改动打算继续更新。",
                "这楼凭一两个片段就下结论的有点多，我再等等。",
                "回复 3L：我也想看同一版本的反馈，省得大家各说各话。"
            },
            new[]
            {
                "Once more people have firsthand experience, we can compare the changes mentioned in the announcement.",
                "I'd like specifics. Scores and talking points only tell me so much.",
                "Can people tag their impressions with the platform and version?",
                "I'm watching for follow-up notes, especially on what will still get updates.",
                "People are drawing conclusions from a clip or two. I'll give it more time.",
                "Reply #3: Comparing notes from the same version would make this discussion clearer."
            }
        };

        private static readonly string[][] genericDiscussion =
        {
            new[]
            {
                "这条消息值得单独开楼，后续有公告请贴在一起。",
                "想看更完整的说法，先别一句话把事情定性。",
                "有人有一手出处吗？希望把原文和转述分开。",
                "等工作室下一次更新，看看会具体影响哪些安排。",
                "先观望，评论刷得比消息更新还快。",
                "回复 3L：有新进展记得标个日期，免得又把旧消息翻出来。"
            },
            new[]
            {
                "Worth a dedicated thread. Please collect any follow-up announcements here.",
                "I'd like a fuller account before trying to sum this up in one sentence.",
                "Does anyone have a primary source? It'd help to distinguish it from retellings.",
                "I'll wait for the studio to explain which plans are affected.",
                "I'm keeping an eye on this. Comments are coming in faster than updates.",
                "Reply #3: Please date any new developments so old news doesn't get recycled."
            }
        };
    }
}
