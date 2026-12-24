/* Sample account, vendor catalogue and provisional pricing.
   Sample data bundled with this test build. Each object is shaped like the document the app
   will later receive from the backend (MongoDB Atlas behind the API). */
RR.data.account = {
  "profile": {
    "name": "Alex Morgan",
    "email": "alex.morgan@example.com",
    "timeZone": "Europe/London (UTC+0)"
  },
  "vendorCatalogue": [
    {
      "id": "f5",
      "name": "F5",
      "label": "F5 BIG-IP"
    },
    {
      "id": "netscaler",
      "name": "NetScaler",
      "label": "NetScaler"
    },
    {
      "id": "cloudflare",
      "name": "Cloudflare",
      "label": "Cloudflare"
    },
    {
      "id": "aws",
      "name": "AWS",
      "label": "AWS"
    },
    {
      "id": "azure",
      "name": "Microsoft Azure",
      "label": "Microsoft Azure"
    },
    {
      "id": "imperva",
      "name": "Imperva",
      "label": "Imperva"
    }
  ],
  "pricing": {
    "currency": "EUR",
    "standard": 9,
    "includedVendors": 3,
    "additionalVendor": 2,
    "trialDays": 3,
    "provisional": true
  },
  "subscription": {
    "nextBillingDate": "24 Jan 2027",
    "trialEnded": "24 Nov 2026",
    "trialEnds": "27 Dec 2026",
    "trialRemaining": "3 days"
  }
};
