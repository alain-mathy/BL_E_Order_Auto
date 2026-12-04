window.authHelper = {
    login: async function (url, data) {
        const response = await fetch(url, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        return response.ok;
    },
    logout: async function (url) {
        const response = await fetch(url, {
            method: 'POST'
        });
        return response.ok;
    },
    updateProfile: async function (url, data) {
        const response = await fetch(url, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        return response.ok;
    }
};
