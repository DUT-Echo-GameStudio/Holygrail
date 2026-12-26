# Holygrail
## 一、项目简介
prepare for CUSGA 2027!

## 二、项目结构
以下展示的是`Assets`目录下的主要目录及说明：

```plain
├─Art            存各类美术资源+预制体
├─Editor         编辑器脚本
├─Fonts          游戏字体
├─Fungus         对话系统插件
├─QFramework     QFramework框架源码        
├─Resources      数据资源
│  └─Behaviours  AI行为，比如战斗/逃跑
├─Scenes         游戏场景
├─Scripts        游戏脚本
│  ├─Command     QF框架中，上层向下层发送增删改的命令
│  ├─Event       QF框架中，下层向上层反馈的事件
│  ├─Game        Gameplay相关业务
│  ├─Interface   Gameplay相关接口
│  ├─Model       QF存数据用的模型
│  ├─System      QF游戏系统，包含思考、导演系统等
│  └─Utility     QF/自定义工具(前者有Utility结尾，后者没有)
└─Settings       渲染管线的配置文件(URP)
```

## 三、开发指南
![qf渐进架构](Docs/qf渐进架构.png)
为了减少不必要的轮子+便于维护，本项目基于[QFramework](https://qf.readthedocs.io/zh-cn/latest/index.html)开发，可以自己简单学一下，还挺好用。QF自带一套样例，导入`QFramework\Framework\Examples.unitypackage`后就能看到各种小游戏和工具案例。开发时遵循上图的原型/独立游戏架构即可，甚至一些功能用原生Unity也行，避免过度包装。

在人工调试时，可以按F1开启Debug UI，执行一些神秘指令；可以按F2开关角色头顶上的信息（比如速度、血量、AI状态啥的）；同时还有诸如`InteractArea` `EntityInfoDisplay`之类的组件可以用，可以直接在`Prefabs`中找到，前者负责控制NPC交互范围（前提是NPC挂载了`NPCInteractable`脚本），后者负责显示角色信息（如血量、速度、AI行为）。

![图1](Docs/Pasted%20image%2020261226141148.png)

![图2](Docs/Pasted%20image%2020261226134022.png)

![图3](Docs/Pasted%20image%2020261226152022.png)

其次，让你的Agent学一下`qframework-unity-skill`（同时QF本地也有各种Guideline可以看），防止空气的DS那样乱拉屎。