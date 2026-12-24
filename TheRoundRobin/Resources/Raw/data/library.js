/* Delivered insights, newest first: the list behind History and Saved.
   Sample data bundled with this test build. Each object is shaped like the document the app
   will later receive from the backend (MongoDB Atlas behind the API). */
RR.data.library = [
  {
    "_id": "f5-oneconnect",
    "day": "Thursday, 24 December",
    "vendorId": "f5",
    "vendor": "F5 BIG-IP",
    "product": "LTM",
    "title": "Understanding OneConnect",
    "durationLabel": "90 sec",
    "insightId": "f5-oneconnect",
    "today": true
  },
  {
    "_id": "f5-pga",
    "day": "Wednesday, 23 December",
    "vendorId": "f5",
    "vendor": "F5 BIG-IP",
    "product": "LTM",
    "title": "Understanding Priority Group Activation",
    "durationLabel": "90 sec"
  },
  {
    "_id": "ns-cs",
    "day": "Wednesday, 23 December",
    "vendorId": "netscaler",
    "vendor": "NETSCALER",
    "product": "ADC",
    "title": "Understanding Content Switching",
    "durationLabel": "75 sec"
  },
  {
    "_id": "cf-waf",
    "day": "Wednesday, 23 December",
    "vendorId": "cloudflare",
    "vendor": "CLOUDFLARE",
    "product": "Security",
    "title": "Understanding Managed WAF Rules",
    "durationLabel": "90 sec"
  },
  {
    "_id": "f5-wideips",
    "day": "Tuesday, 22 December",
    "vendorId": "f5",
    "vendor": "F5 BIG-IP",
    "product": "DNS",
    "title": "Understanding Wide IPs",
    "durationLabel": "90 sec"
  },
  {
    "_id": "ns-sg",
    "day": "Tuesday, 22 December",
    "vendorId": "netscaler",
    "vendor": "NETSCALER",
    "product": "ADC",
    "title": "Understanding Service Groups",
    "durationLabel": "60 sec"
  },
  {
    "_id": "cf-origin",
    "day": "Tuesday, 22 December",
    "vendorId": "cloudflare",
    "vendor": "CLOUDFLARE",
    "product": "Networking",
    "title": "Understanding Origin Rules",
    "durationLabel": "75 sec"
  },
  {
    "_id": "f5-vs-precedence",
    "day": "Monday, 21 December",
    "vendorId": "f5",
    "vendor": "F5 BIG-IP",
    "product": "LTM",
    "title": "Virtual server precedence: destination, source, port",
    "durationLabel": "60 sec",
    "insightId": "f5-vs-precedence"
  },
  {
    "_id": "ns-resp",
    "day": "Monday, 21 December",
    "vendorId": "netscaler",
    "vendor": "NETSCALER",
    "product": "ADC",
    "title": "Understanding Responder Policies",
    "durationLabel": "60 sec"
  },
  {
    "_id": "cf-tiered",
    "day": "Monday, 21 December",
    "vendorId": "cloudflare",
    "vendor": "CLOUDFLARE",
    "product": "Performance",
    "title": "Understanding Tiered Cache",
    "durationLabel": "75 sec"
  },
  {
    "_id": "f5-access",
    "day": "Friday, 18 December",
    "vendorId": "f5",
    "vendor": "F5 BIG-IP",
    "product": "APM",
    "title": "Understanding Access Profiles",
    "durationLabel": "90 sec"
  },
  {
    "_id": "ns-rewrite18",
    "day": "Friday, 18 December",
    "vendorId": "netscaler",
    "vendor": "NETSCALER",
    "product": "ADC",
    "title": "Understanding Monitors",
    "durationLabel": "60 sec"
  },
  {
    "_id": "cf-pagerules",
    "day": "Friday, 18 December",
    "vendorId": "cloudflare",
    "vendor": "CLOUDFLARE",
    "product": "Performance",
    "title": "Understanding Cache Rules",
    "durationLabel": "75 sec"
  },
  {
    "_id": "cf-rate",
    "day": "Thursday, 17 December",
    "vendorId": "cloudflare",
    "vendor": "CLOUDFLARE",
    "product": "Security",
    "title": "Understanding Rate Limiting Rules",
    "durationLabel": "75 sec"
  },
  {
    "_id": "f5-snat",
    "day": "Tuesday, 15 December",
    "vendorId": "f5",
    "vendor": "F5 BIG-IP",
    "product": "LTM",
    "title": "Understanding SNAT Automap",
    "durationLabel": "75 sec"
  },
  {
    "_id": "ns-rewrite",
    "day": "Tuesday, 15 December",
    "vendorId": "netscaler",
    "vendor": "NETSCALER",
    "product": "ADC",
    "title": "Understanding Rewrite Policies",
    "durationLabel": "60 sec"
  },
  {
    "_id": "f5-persist",
    "day": "Friday, 11 December",
    "vendorId": "f5",
    "vendor": "F5 BIG-IP",
    "product": "LTM",
    "title": "Understanding Persistence Profiles",
    "durationLabel": "90 sec"
  },
  {
    "_id": "cf-argo",
    "day": "Wednesday, 9 December",
    "vendorId": "cloudflare",
    "vendor": "CLOUDFLARE",
    "product": "Networking",
    "title": "Understanding Argo Smart Routing",
    "durationLabel": "75 sec"
  },
  {
    "_id": "f5-sigs",
    "day": "Monday, 7 December",
    "vendorId": "f5",
    "vendor": "F5 BIG-IP",
    "product": "ASM",
    "title": "Understanding Attack Signatures",
    "durationLabel": "90 sec"
  },
  {
    "_id": "ns-ssl",
    "day": "Monday, 7 December",
    "vendorId": "netscaler",
    "vendor": "NETSCALER",
    "product": "ADC",
    "title": "Understanding SSL Profiles",
    "durationLabel": "60 sec"
  }
];

/* Bookmarks the sample account starts with. */
RR.data.savedAtStart = ["f5-wideips", "cf-rate", "f5-snat", "ns-rewrite", "f5-persist", "cf-argo", "f5-sigs", "ns-ssl"];
