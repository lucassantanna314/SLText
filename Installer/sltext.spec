%global debug_package %{nil}
%global _build_id_links none
# O binário é single-file self-contained: strip/brp quebram o bundle .NET.
%global __os_install_post %{nil}
%global __strip /bin/true
AutoReqProv: no

Name:           sltext
Version:        %{pkg_version}
Release:        1%{?dist}
Summary:        Editor de texto moderno escrito em C# e SkiaSharp
License:        GPL-3.0-or-later
URL:            https://github.com/lucassantanna314/SLText
BuildArch:      x86_64

Requires:       glfw
Requires:       mesa-libGL
Requires:       mesa-libGLES
Requires:       libX11
Requires:       libXcursor
Requires:       libXi
Requires:       libXinerama
Requires:       libXrandr
Requires:       fontconfig
Requires:       xclip
Requires:       xsel

%description
SLText é um editor de texto leve, focado em desenvolvedores,
com renderização acelerada por GPU (SkiaSharp + OpenGL).

%install
mkdir -p %{buildroot}%{_bindir}
mkdir -p %{buildroot}%{_datadir}/applications
mkdir -p %{buildroot}%{_datadir}/icons/hicolor/256x256/apps
mkdir -p %{buildroot}%{_datadir}/metainfo
# O publish traz bibliotecas nativas (libSkiaSharp.so, libnfd.so) e Assets ao lado do
# executável; tudo precisa ficar na mesma pasta.
mkdir -p %{buildroot}%{_prefix}/lib/sltext
cp -a %{stage_dir}/app/. %{buildroot}%{_prefix}/lib/sltext/
chmod 0755 %{buildroot}%{_prefix}/lib/sltext/SLText
find %{buildroot}%{_prefix}/lib/sltext -name '*.so*' -exec chmod 0755 {} +
cat > %{buildroot}%{_bindir}/sltext <<'EOT'
#!/bin/sh
exec %{_prefix}/lib/sltext/SLText "$@"
EOT
chmod 0755 %{buildroot}%{_bindir}/sltext
install -m 0644 %{stage_dir}/sltext.desktop %{buildroot}%{_datadir}/applications/sltext.desktop
install -m 0644 %{stage_dir}/sltext.png %{buildroot}%{_datadir}/icons/hicolor/256x256/apps/sltext.png
install -m 0644 %{stage_dir}/sltext.metainfo.xml %{buildroot}%{_datadir}/metainfo/sltext.metainfo.xml

%files
%{_bindir}/sltext
%{_prefix}/lib/sltext
%{_datadir}/applications/sltext.desktop
%{_datadir}/icons/hicolor/256x256/apps/sltext.png
%{_datadir}/metainfo/sltext.metainfo.xml

%changelog
* Sat Nov 28 2026 LucasSantanna <lucassantanna1995@gmail.com> - %{pkg_version}-1
- Build automático via GitHub Actions
