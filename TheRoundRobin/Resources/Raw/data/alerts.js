/* Alerts, newest first. All fictional examples for design purposes.
   Sample data bundled with this test build. Each object is shaped like the document the app
   will later receive from the backend (MongoDB Atlas behind the API). */
RR.data.alerts = [
  {
    "_id": "a1",
    "category": "security",
    "organisation": "F5 BIG-IP",
    "title": "Critical vulnerability disclosed in BIG-IP",
    "summary": "Vendor advisory identifies a vulnerability requiring immediate assessment of affected deployments.",
    "day": "Today, Thursday 24 December",
    "time": "09:42",
    "severity": "CRITICAL",
    "detail": {
      "published": "Thu 24 Dec 2026, 09:42",
      "facts": [
        {
          "label": "CVE identifier",
          "value": "[CVE-YYYY-NNNNN]",
          "mono": true
        },
        {
          "label": "Affected products",
          "value": "BIG-IP [AFFECTED MODULES AND VERSIONS]"
        }
      ],
      "sections": [
        {
          "title": "Summary",
          "text": "Vendor advisory identifies a vulnerability requiring immediate assessment of affected deployments. [VULNERABILITY DESCRIPTION]"
        },
        {
          "title": "Technical and operational implications",
          "text": "Devices running affected versions may be exposed until they are updated or mitigated. Exposure depends on whether the affected component is reachable from untrusted networks."
        },
        {
          "title": "Recommended actions",
          "steps": [
            "Identify devices running affected versions.",
            "Apply the fixed release or the mitigation in the advisory.",
            "Review logs for the indicators the advisory describes."
          ]
        }
      ],
      "sources": [
        "F5 security advisory [ARTICLE NUMBER]",
        "CVE record [CVE-YYYY-NNNNN]"
      ]
    }
  },
  {
    "_id": "a2",
    "category": "news",
    "organisation": "HMRC",
    "title": "Major cybersecurity incident publicly disclosed",
    "summary": "Authorities publish initial information about a cybersecurity incident affecting a government organisation.",
    "day": "Today, Thursday 24 December",
    "time": "08:15",
    "detail": {
      "published": "Thu 24 Dec 2026, 08:15",
      "facts": [
        {
          "label": "Organisation affected",
          "value": "HMRC"
        },
        {
          "label": "Status",
          "value": "Publicly disclosed, investigation ongoing"
        }
      ],
      "sections": [
        {
          "title": "Summary",
          "text": "Authorities publish initial information about a cybersecurity incident affecting a government organisation. [INCIDENT DETAILS]"
        },
        {
          "title": "Technical and operational implications",
          "text": "The cause has not been published and no vendor product has been named. There is no action for the technologies you follow unless a vendor advisory is issued. A security alert will follow if one is."
        }
      ],
      "sources": [
        "Official statement [SOURCE]",
        "National cyber security authority notice [SOURCE]"
      ]
    }
  },
  {
    "_id": "a3",
    "category": "security",
    "organisation": "NETSCALER",
    "title": "Security advisory published for NetScaler Gateway",
    "summary": "Administrators advised to review affected software versions and available updates.",
    "day": "Wednesday, 23 December",
    "time": "16:30",
    "severity": "HIGH"
  },
  {
    "_id": "a4",
    "category": "news",
    "organisation": "EUROPEAN RETAILER",
    "title": "Customer data breach publicly confirmed",
    "summary": "Company statement confirms unauthorised access to customer records and an ongoing investigation.",
    "day": "Wednesday, 23 December",
    "time": "11:05"
  },
  {
    "_id": "a5",
    "category": "security",
    "organisation": "CLOUDFLARE",
    "title": "Security advisory published for managed WAF rules",
    "summary": "Advisory describes a rule bypass under specific configurations. Review recommended.",
    "day": "Monday, 21 December",
    "time": "14:20",
    "severity": "MEDIUM"
  },
  {
    "_id": "a6",
    "category": "news",
    "organisation": "TELECOMS OPERATOR",
    "title": "Service disruption attributed to cyberattack",
    "summary": "Operator confirms a network intrusion and outlines the services affected.",
    "day": "Monday, 21 December",
    "time": "07:50"
  }
];

/* Alerts the sample account has already read. */
RR.data.readAtStart = ["a4", "a5", "a6"];
