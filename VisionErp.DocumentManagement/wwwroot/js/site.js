const THEME_KEY = 'vision-erp-theme';
const CDN = 'https://cdn.syncfusion.com/ej2/35.2.17/';

function applyTheme(dark) {
    document.documentElement.dataset.theme = dark ? 'dark' : 'light';
    document.getElementById('theme-css').href = CDN + (dark ? 'material3-dark.css' : 'material3.css');
    localStorage.setItem(THEME_KEY, dark ? 'dark' : 'light');
}

function onThemeChange(args) {
    applyTheme(args.checked);
}

function showToast(title, content, kind) {
    const toast = document.getElementById('toast').ej2_instances[0];
    toast.show({ title: title, content: content, cssClass: kind === 'error' ? 'e-toast-danger' : 'e-toast-success' });
}

function toggleNav() {
    document.getElementById('navSidebar').ej2_instances[0].toggle();
}

const PANELS = { po: 'panel-po', extract: 'panel-extract', merge: 'panel-merge' };

function showPanel(id) {
    if (!PANELS[id]) id = 'po';
    Object.keys(PANELS).forEach(function (key) {
        document.getElementById(PANELS[key]).hidden = key !== id;
    });
    if (location.hash !== '#' + id) history.replaceState(null, '', '#' + id);
    return id;
}

function onNavSelect(args) {
    showPanel(args.data.id);
    // On narrow screens the sidebar overlays the content, so close it after choosing.
    const sidebar = document.getElementById('navSidebar').ej2_instances[0];
    if (!window.matchMedia('(min-width: 768px)').matches) sidebar.hide();
}

window.addEventListener('load', function () {
    const list = document.getElementById('navList').ej2_instances[0];
    const id = showPanel(location.hash.slice(1));
    list.selectItem({ id: id });

    const toggle = document.getElementById('themeSwitch').ej2_instances[0];
    toggle.checked = localStorage.getItem(THEME_KEY) === 'dark';
});
