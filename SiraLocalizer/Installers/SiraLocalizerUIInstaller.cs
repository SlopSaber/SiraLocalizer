using Zenject;
using SiraLocalizer.UI;

namespace SiraLocalizer.Installers
{
    internal class SiraLocalizerUIInstaller : Installer
    {
        public override void InstallBindings()
        {
#if LEGATO_NATIVE_POLYGLOT
            Container.BindInterfacesTo<LegacyLanguageMenu>().AsSingle();
#else
            Container.BindInterfacesTo<LanguageSettingCreator>().AsSingle();
#endif
        }
    }
}
