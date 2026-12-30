

export function showJsMsg(msg) {
    alert(msg)
}
const key_token_data = "jwt_token"
const key_token_ts = "jwt_ts"
const key_dev_id = "dev_id"
const key_dev_configure = "dev_configure"
export function set_JwtToken_Msg(msg) {
    localStorage.setItem(key_token_data, msg);
}
export function set_JwtToken_TS(ts) {
    localStorage.setItem(key_token_ts, ts);
}
export function set_SoftwariConfigure(str) {
    localStorage.setItem(key_dev_configure, str);
}
export function set_Data_KeyValue(k,v) {
    localStorage.setItem(k, v);
}
export function get_JwtToken_Msg() {
    let token = localStorage.getItem(key_token_data);
    if (token) {
        return token
    } else {
        return "";
    }
}
export function get_JwtToken_TS() {
    let ts = localStorage.getItem(key_token_ts);
    if (ts) {
        return ts
    } else {
        return "";
    }
}
export function get_SoftwariConfigure() {
    let cfg = localStorage.getItem(key_dev_configure);
    if (cfg) {
        return cfg
    } else {
        return "";
    }
}
export function get_Data_KeyValue(k) {
    let data = localStorage.getItem(k);
    if (data) {
        return data
    } else {
        return "";
    }
}

export function get_DevID() {
    let devid = localStorage.getItem(key_dev_id)
    if (devid) {
        return devid;
    } 
    let now = new Date()
    devid = "sensor-" + now.toISOString();
    localStorage.setItem(key_dev_id, devid);

    return devid;
}