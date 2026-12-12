# AutoMapper 16 产品适配器

复用同仓 `Abp.AutoMapper` 的类型和模块注册。继承 [经典 ABP 10.5.0](https://github.com/aspnetboilerplate/aspnetboilerplate/tree/c1123879eac67813ef81f6b2807f80d0e7983cb7/src/Abp.AutoMapper) 的 MIT 来源，许可随包提供。兼容对照为原 AbpCore 的 `Abp.AutoMapper` 10.5.0-hangjia.1。

本项目用 `ABP_PLASTIC_AUTOMAPPER` 选择带有 `NullLoggerFactory.Instance` 的公开构造器。公共 14.x 项目保留原构造器。两个包都提供 `Abp.AutoMapper.dll`，同一应用只能选择一个。产品线使用 AutoMapper 16.2.0 和 Collection 13.0.0，使用方按各自许可配置。
