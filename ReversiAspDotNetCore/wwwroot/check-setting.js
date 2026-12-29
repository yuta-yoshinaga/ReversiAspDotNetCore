// The page before the shared one saved names such as mMode, and the chosen numbers as text. This runs
// first and converts those settings. The shared func.js repairs damaged ones itself.
(function () {
    var key = 'appSetting-aspdotnetcore';
    var saved = localStorage.getItem(key);
    var setting;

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
        return;
    }
    if (setting === null || typeof setting !== 'object' || Object.prototype.toString.call(setting) === '[object Array]') {
        return;
    }
    if (setting.Mode === undefined && setting.mMode !== undefined) {
        localStorage.setItem(key, JSON.stringify(convert(setting)));
    }
}());
