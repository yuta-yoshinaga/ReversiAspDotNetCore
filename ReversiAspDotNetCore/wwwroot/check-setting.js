// The shared func.js puts the saved theme into a selector, so a damaged value would stop the page
// before it draws the board. This runs first and repairs the saved settings. It also converts the
// settings of the page before the shared one, which saved names such as mMode and numbers as text.
(function () {
    var key = 'appSetting-aspdotnetcore';
    var saved = localStorage.getItem(key);
    var setting;
    var theme;

    function convert(old) {
        var converted = new ReversiSetting();
        Object.keys(converted).forEach(function (name) {
            var value = old['m' + name];
            if (typeof converted[name] === 'number' && typeof value === 'string' && /^\d+$/.test(value)) {
                value = Number(value);
            }
            if (typeof value === typeof converted[name]) {
                converted[name] = value;
            }
        });
        return converted;
    }

    if (saved === null) {
        return;
    }
    try {
        setting = JSON.parse(saved);
    } catch (error) {
        localStorage.removeItem(key);
        return;
    }
    if (setting === null || typeof setting !== 'object' || Object.prototype.toString.call(setting) === '[object Array]') {
        localStorage.removeItem(key);
        return;
    }
    if (setting.Mode === undefined && setting.mMode !== undefined) {
        setting = convert(setting);
    }
    theme = setting.Theme;
    if (typeof theme !== 'string' || !/^[A-Za-z]+$/.test(theme) ||
        REVERSI_MARKUP.indexOf('id="mTheme"') < 0 ||
        REVERSI_MARKUP.substring(REVERSI_MARKUP.indexOf('id="mTheme"')).indexOf('value="' + theme + '"') < 0) {
        setting.Theme = new ReversiSetting().Theme;
    }
    localStorage.setItem(key, JSON.stringify(setting));
}());
