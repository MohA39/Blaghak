#!/usr/bin/env python3
"""
What it does:
- Reads an NYPD CSV with fields (CMPLNT_NUM, BORO_NM, CMPLNT_FR_DT, ...)
- Maps each row to required Blaghak MVP fields: Region, Description, channel
- Optionally generates: Government ID, Address, Full Name, Phone number
- Uses Mimesis for synthetic data.
- Uses an LLM in LLaMA .CPP to generate report content
- Adds these generated reports to the database

Configuration:
- Edit the CONFIG dict to tune mappings, channel probabilities, llama endpoint, etc.
"""

import argparse
import random
import pandas as pd
import numpy as np
from tqdm import tqdm
import requests
from mimesis import Person
from mimesis import Address
from mimesis.locales import Locale
from datetime import datetime, timezone, timedelta

import base64
import json
import psycopg2
import os
from datetime import datetime
from cryptography.hazmat.primitives.asymmetric import x25519
from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.kdf.hkdf import HKDF
from cryptography.hazmat.primitives.ciphers.aead import AESGCM
import secrets
from typing import List, Optional, Dict, Any

# CONFIGURATION
CONFIG = {
    # Simple mapping from BORO_NM (NYPD) to Egyptian "Region" buckets.
    # The target regions can be adjusted to match more granular Egyptian admin regions.
    # Values are lists where the first element is a target region name and the second is a weight multiplier.
"EGYPT_GOVERNORATES": {
    "Cairo": 0.20,
    "Giza": 0.16,
    "Alexandria": 0.11,
    "Dakahlia": 0.06,
    "Sharqia": 0.06,
    "Qalyubia": 0.05,
    "Gharbia": 0.05,
    "Minya": 0.04,
    "Sohag": 0.04,
    "Asyut": 0.03,
    "Beheira": 0.03,
    "Kafr El Sheikh": 0.02,
    "Faiyum": 0.02,
    "Beni Suef": 0.02,
    "Ismailia": 0.015,
    "Suez": 0.015,
    "Damietta": 0.015,
    "Port Said": 0.015,
    "Luxor": 0.01,
    "Aswan": 0.01,
    "Red Sea": 0.01,
    "New Valley": 0.005,
    "Matrouh": 0.005,
    "North Sinai": 0.005,
    "South Sinai": 0.005,
    "Monufia": 0.03,
    "Qena": 0.02,
},

    "BORO_TO_GOVS": {
    "BROOKLYN": ["Cairo", "Giza", "Qalyubia"],
    "MANHATTAN": ["Alexandria", "Port Said"],
    "BRONX": ["Minya", "Sohag", "Asyut"],
    "QUEENS": ["Sharqia", "Dakahlia", "Beheira"],
    "STATEN ISLAND": ["Luxor", "Aswan", "Red Sea"],
},

    # If an input BORO_NM is missing, sample region by these weights (region_name: weight)
    "region_prior_weights": {
        "Cairo": 0.45,
        "Giza": 0.18,
        "Alexandria": 0.10,
        "Aswan": 0.04,
        "Luxor": 0.03,
        "Port Said": 0.03,
        "Suez": 0.02,
        "DeltaTown": 0.05,
        "SinaiTown": 0.04,
        "Other": 0.06
    },

    # Channels distribution (Tor, I2P, clearnet)
    "channels": {
        "tor": 0.15,
        "i2p": 0.05,
        "clearnet": 0.80
    },

    # Fraction of records where optional metadata is filled
    "optional_fill_rates": {
        "government_id": 0.25,
        "address": 0.9,
        "full_name": 0.7,
        "phone_number": 0.5,
    },
    "crime_categories": {
"Foreign currency trafficking": 0.05,
"Human organ trafficking": 0.01,
"Drug trafficking": 0.06,
"Harassment and rape": 0.02,
"Threats and extortion": 0.06,
"Terrorism": 0.04,
"Armed robbery": 0.04,
"Murder and attempted murder": 0.06,
"Theft or destruction of public funds": 0.05,
"Fighting": 0.07,
"Commercial fraud": 0.05,
"Thefts": 0.07,
"Embezzlement": 0.06,
"Scams and fraud": 0.06,
"Checks and banknotes": 0.06,
"Child kidnapping": 0.04,
"Financial corruption": 0.05,
"Administrative corruption": 0.06,
"Medical negligence": 0.03,
"Accidents": 0.06
    },
    "use_llama": True,
    "llama": {
        "endpoint": "http://localhost:8080/v1/chat/completions",
        "headers": {},
        "max_tokens": 256,
        "temperature": 0.7,
    },
    "seed": 42,

    # Column names in input CSV
    "input_columns": [
        "CMPLNT_NUM","ADDR_PCT_CD","BORO_NM","CMPLNT_FR_DT","CMPLNT_FR_TM","CMPLNT_TO_DT","CMPLNT_TO_TM",
        "CRM_ATPT_CPTD_CD","HADEVELOPT","HOUSING_PSA","JURISDICTION_CODE","JURIS_DESC","KY_CD","LAW_CAT_CD",
        "LOC_OF_OCCUR_DESC","OFNS_DESC","PARKS_NM","PATROL_BORO","PD_CD","PD_DESC","PREM_TYP_DESC","RPT_DT",
        "STATION_NAME","SUSP_AGE_GROUP","SUSP_RACE","SUSP_SEX","TRANSIT_DISTRICT","VIC_AGE_GROUP","VIC_RACE",
        "VIC_SEX","X_COORD_CD","Y_COORD_CD","Latitude","Longitude","Lat_Lon","New Georeferenced Column"
    ],
    "server_jwk": {}
}


DB_DSN = os.environ.get("DB_DSN")
HKDF_INFO_PREFIX = b"envelope-x25519-v1:"
AES_GCM_IV_BYTES = 12
AES_KEY_LEN = 32  # 256-bit


def b64url_encode(b: bytes) -> str:
    return base64.urlsafe_b64encode(b).rstrip(b"=").decode("ascii")


def b64url_decode(s: str) -> bytes:
    s2 = s + "=" * ((4 - len(s) % 4) % 4)
    return base64.urlsafe_b64decode(s2.encode("ascii"))


def load_server_key_from_jwk(jwk: Dict[str, Any]):
    if isinstance(jwk, str):
        return b64url_decode(jwk), None
    if not isinstance(jwk, dict):
        raise ValueError("server key must be jwk dict or base64url x string")
    x = jwk.get("x")
    if not x:
        raise ValueError("server jwk missing 'x'")
    kid = jwk.get("kid")
    return b64url_decode(x), kid


def derive_kek(shared_secret: bytes, info: bytes) -> bytes:
    hkdf = HKDF(
        algorithm=hashes.SHA256(),
        length=AES_KEY_LEN,
        salt=b"",   # empty salt
        info=info,
    )
    return hkdf.derive(shared_secret)


def rand_bytes(n: int) -> bytes:
    return secrets.token_bytes(n)


def encrypt_with_aes_gcm(key: bytes, plaintext: bytes, iv: Optional[bytes] = None, aad: Optional[bytes] = None) -> bytes:
    if iv is None:
        iv = rand_bytes(AES_GCM_IV_BYTES)
    aesgcm = AESGCM(key)
    ct = aesgcm.encrypt(iv, plaintext, aad)
    return iv, ct


def build_envelope_payload(
    server_jwk: Dict[str, Any],
    clear_obj: Dict[str, Any],
    enc_obj: Dict[str, Any],
) -> Dict[str, Any]:

    server_pub_x, server_kid = load_server_key_from_jwk(server_jwk)
    server_pub = x25519.X25519PublicKey.from_public_bytes(server_pub_x)

    eph_priv = x25519.X25519PrivateKey.generate()
    eph_pub = eph_priv.public_key()
    eph_pub_raw = eph_pub.public_bytes(encoding=serialization.Encoding.Raw, format=serialization.PublicFormat.Raw)

    shared_secret = eph_priv.exchange(server_pub)  # 32 bytes
    kid_suffix = (server_kid or "nokid").encode("utf-8")
    info = HKDF_INFO_PREFIX + kid_suffix
    kek = derive_kek(shared_secret, info)
    dek = rand_bytes(AES_KEY_LEN)
    wrap_iv = rand_bytes(AES_GCM_IV_BYTES)
    aesgcm_kek = AESGCM(kek)
    wrapped_dek = aesgcm_kek.encrypt(wrap_iv, dek, None)  # ciphertext||tag
    form_plain = json.dumps(enc_obj, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    data_iv = rand_bytes(AES_GCM_IV_BYTES)
    aesgcm_dek = AESGCM(dek)
    data_ct = aesgcm_dek.encrypt(data_iv, form_plain, None)



    # build payload
    payload = {
        "version": "envelope-x25519-v1",
        "kid": server_kid,
        **clear_obj,
        "eph_pub": b64url_encode(eph_pub_raw),
        "wrapped_dek": b64url_encode(wrapped_dek),
        "wrap_iv": b64url_encode(wrap_iv),
        "data_iv": b64url_encode(data_iv),
        "data_ct": b64url_encode(data_ct),
        "files": [],
    }


def insert_into_db(payload: Dict[str, Any]):
    conn = psycopg2.connect(DB_DSN)
    try:
        with conn:
            print(payload.get("created_at"))
            with conn.cursor() as cur:
                cur.execute(
                    """
                    INSERT INTO intake.submissions
                    (channel, region, version, kid, eph_pub, wrapped_dek, wrap_iv, data_iv, data_ct, files, created_at)
                    VALUES (%s,%s,%s,%s,%s,%s,%s,%s,%s,%s, %s)
                    """,
                    [
                        payload.get("channel"),
                        payload.get("region"),
                        payload.get("version"),
                        payload.get("kid"),
                        payload.get("eph_pub"),
                        payload.get("wrapped_dek"),
                        payload.get("wrap_iv"),
                        payload.get("data_iv"),
                        payload.get("data_ct"),
                        json.dumps(payload.get("files", [])),
                        payload.get("created_at"),  # ensure JSON string, will be stored in JSON column
                    ],
                )

        print("Inserted envelope into DB.")
    finally:
        conn.close()



person = Person(locale=Locale.AR_EG, seed=CONFIG["seed"])
address = Address(locale=Locale.AR_EG)

random.seed(CONFIG["seed"])
np.random.seed(CONFIG["seed"])

def normalize_col(s: Optional[str]) -> str:
    if pd.isna(s):
        return ""
    return str(s).strip().upper()

def weighted_choice(choices: Dict[str, float]) -> str:
    names = list(choices.keys())
    weights = np.array(list(choices.values()), dtype=float)
    weights = weights / weights.sum()
    return np.random.choice(names, p=weights)

def map_region(us_boro):
    us_boro = (us_boro or "").upper().strip()
    if us_boro in CONFIG["BORO_TO_GOVS"]:

        if random.random() < 0.7:
            return random.choice(CONFIG["BORO_TO_GOVS"][us_boro])
        else:
            return random.choices(
                population=list(CONFIG["EGYPT_GOVERNORATES"].keys()),
                weights=list(CONFIG["EGYPT_GOVERNORATES"].values()),
                k=1
            )[0]
    else:
        # fallback: fully weighted distribution
        return random.choices(
            population=list(CONFIG["EGYPT_GOVERNORATES"].keys()),
            weights=list(CONFIG["EGYPT_GOVERNORATES"].values()),
            k=1
        )[0]

def choose_channel() -> str:
    return weighted_choice(CONFIG["channels"])

def choose_crime_category() -> str:
    return weighted_choice(CONFIG["crime_categories"])

def make_synthetic_gov_id() -> str:
    century = random.choice([2, 3])
    year = random.randint(24, 70)  # 1970–2024
    month = random.randint(1, 12)
    day = random.randint(1, 28)
    gov_code = random.randint(1, 27)
    serial = random.randint(0, 9999)
    check_digit = random.randint(0, 9)
    return f"{century}{year:02d}{month:02d}{day:02d}{gov_code:02d}{serial:04d}{check_digit}"

def make_synthetic_phone(region: str) -> str:
    prefixes = ["10","11","12","15"]  # common mobile prefixes
    pref = random.choice(prefixes)
    number = f"+20{pref}{random.randint(20000000,99999999)}"
    return number

def llama_generate_description(prompt: str) -> Optional[str]:
    cfg = CONFIG["llama"]
    endpoint = cfg["endpoint"]
    headers = cfg.get("headers", {})
    payload = {
        "messages": [
            {"role": "system", "content": "You are generating police reports."},
            {"role": "user", "content": prompt}
        ],
        "max_tokens": cfg.get("max_tokens", 512),
    }
    try:
        r = requests.post(endpoint, json=payload, headers=headers, timeout=300)
        r.raise_for_status()
        data = r.json()

        return data["choices"][0]["message"]["content"].strip()
    except Exception as e:
        print(f"[llama_generate_description] Llama request failed: {e}")
        return None

def convert_row_to_report(row: pd.Series) -> Dict[str, Any]:
    """
    Given a DataFrame row from the NYPD CSV, produce a mapped Blaghak report dict.
    """
    # Required fields
    boro = row.get("BORO_NM", "")
    region = map_region(boro)
    channel = choose_channel()

    # Build a prompt for Llama if enabled
    base_prompt = (
        f"Write a detailed incident report in Arabic, as if filed by a citizen to the police in {region}, Egypt. "
        f"The text should be 2–4 paragraphs long, written in the first person, formal but personal, and include: "
        f"- what happened, "
        f"- when and where it happened, "
        f"- description of suspects if possible, "
        f"- what was stolen or damaged, "
        f"- and the impact on the citizen. "
        f"Avoid salutations like 'Dear Officer' or closing statements, and avoid repeating the input fields. "
        f"The report should sound like a complete, realistic statement given by a citizen to file an official complaint.\n\n"
        f"- Offense type: corruption\n"
        f"- Date/Time: {row.get('CMPLNT_FR_DT', 'Unspecified')} {row.get('CMPLNT_FR_TM', '')}\n\n"
        f"Return only the final Arabic report text without explanations."
    )

    description = llama_generate_description(base_prompt)

    report = {
        "original_complaint_num": row.get("CMPLNT_NUM", ""),
        "timestamp": f"{row.get('CMPLNT_FR_DT','')} {row.get('CMPLNT_FR_TM','')}".strip(),
        "Region": region,
        "Description": description,
        "channel": channel,
    }

    # Optionals (probabilistic)
    rates = CONFIG["optional_fill_rates"]

    if random.random() < rates.get("government_id", 0.0):
        report["Government ID"] = make_synthetic_gov_id()
    else:
        report["Government ID"] = ""

    if random.random() < rates.get("full_name", 0.0):
        report["Full Name"] = person.full_name()
    else:
        report["Full Name"] = ""

    if random.random() < rates.get("address", 0.0):
        report["Address"] = f"{address.address()}"
    else:
        report["Address"] = ""

    if random.random() < rates.get("phone_number", 0.0):
        report["Phone number"] = make_synthetic_phone(region)
    else:
        report["Phone number"] = ""

    report["_ofns_desc"] = row.get("OFNS_DESC", "")
    report["_loc_of_occur_desc"] = row.get("LOC_OF_OCCUR_DESC", "")

    return report

def process_csv(input_csv: str, limit: Optional[int] = None):
    # Read CSV with pandas
    df = pd.read_csv(input_csv, dtype=str, low_memory=False)

    # Ensure expected columns exist
    missing = [c for c in CONFIG["input_columns"] if c not in df.columns]
    if missing:
        print(f"[Warning] Input file missing expected columns: {missing}. Continuing; some fields may be empty.")

    out_records = []
    iterator = df.iterrows()
    total = len(df) if limit is None else min(limit, len(df))
    for idx, (_, row) in tqdm(enumerate(df.iterrows(), start=3810), total=total, desc="Converting"):
        if limit is not None and idx >= limit:
            break
        report = convert_row_to_report(row)

        server_jwk = CONFIG["server_jwk"]

        # Clear fields
        clear_obj = {
            "created_at": report["timestamp"],
            "region": report["Region"],
            "channel": report["channel"]
        }

        dt_local = datetime.strptime(report["timestamp"], "%m/%d/%Y %H:%M:%S")
        dt_local = dt_local.replace(tzinfo=timezone(timedelta(hours=3)))
        dt_utc = dt_local.astimezone(timezone.utc)
        iso_timestamp = dt_utc.strftime("%Y-%m-%dT%H:%M:%S.000Z")

        # Encrypted fields
        enc_obj = {
            "_client_ts": iso_timestamp,
            "address": report["Address"],
            "govid": report["Government ID"],
            "phone": report["Phone number"],
            "fullname": report["Full Name"],
            "content": report["Description"]
        }


        payload = build_envelope_payload(server_jwk, clear_obj, enc_obj)
        insert_into_db(payload)
        out_records.append(report)

    out_df = pd.DataFrame(out_records)
    print(f"Wrote {len(out_df)} reports to database")


def main():
    parser = argparse.ArgumentParser(description="Map NYPD CSV to Blaghak reports.")
    parser.add_argument("input_csv", help="Path to input NYPD CSV")
    parser.add_argument("--limit", type=int, default=None, help="Limit number of rows to process")
    args = parser.parse_args()

    process_csv(args.input_csv, limit=args.limit)

if __name__ == "__main__":
    main()
