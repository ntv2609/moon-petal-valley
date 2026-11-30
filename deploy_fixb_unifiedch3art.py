#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Moonpetal Valley - Fix B: Unified 16-PPU Chapter 3 World Art Pack (Matching Ch1 & Ch2)
- Ghi 12 sprite Chuong 3 chuan 16-PPU (7 gian hang, Cong Le Hoi, Day Co Cau, Hoa Cuc Song, Ban Che Bien, Trai Tim)
- Cap nhat MoonpetalAssetPostprocessor.cs (giu nguyen PPU=32 cho Soil, dat PPU=16 Point cho Ch3 Stalls & Props)
- Tao AutoBuilder_StepFixB_UnifiedCh3Art.cs: reimport dong bo + can chinh lai scale day co & collider 7 quay hang
"""

import base64
import datetime
import os
import shutil
import sys

CH3_PNGS_B64 = {
    "Assets/Art/Sprites/Chapter3/Stalls/stall_bach_farm.png": "iVBORw0KGgoAAAANSUhEUgAAADAAAAAsCAYAAAAjFjtnAAACTUlEQVR4nO2Zz0vbYBjHvw4Zg4mHENgIJQcpEnKQMdjYofQgQ8SDSM+CIB6kiOy0f0GQHaTI2GEMBY9ShgcRERXpQTx4ECmlBA9Bg0rooWx4EbqDJObN+yZ5u8Zk78gHSvM++ebl+eb99dACGRk90ccK6jmlk3QiPNQvLSrffn9AzymdoiahNKonkxUn1f06AHT8JoiG8+aLmpRcZl1w1GgBIEfCvdBzSmdidZx6aHthB6dne1T87chHpKE/2DzF3eGta+IZpRAM4Q0Qi7h5bjJFbdtixtPSexF+BDIDaSO8AWIRXzVspuiiccaMp6X3IvwIuAbql1bf3eEtJVAGgdnyF/fjUNQkvLu+p/RFTcJa5Qcz3q1+SR+m4t5TGGBUo049tFIuYHmjhp+LJbwcH3Tv/95pY6pSpTp+aqz2w7e/mKOmkFcw+SH/eONV6alyC+TzdIHIgaucDuTm8a3nlYdqdWDhPSH5tXpCPRal4ekjjJ4XcfPcjDzyozQ8fQQROQJTlSpQYd9742sbVqtrDU8fYXBNIWIteNkyoDrXFwZUli5Kw9NHCD1Nob2h54lpguAaga1jg2h/L8mQh1XMAoD6AgBgN03MVe1YNVr+dTwGnF0nDl1cGgf+bdSH3YzeNeLShMFlgN4ZZA5dXJpwmKXESrnA3UGSfPpaiy4lREN4A8w1sLxRSzqPvybwx935MfJErJst6KqUeMzh267BrEaFn0KZgbTJDKRN4C70r/3JcdRo/Z+7EOVIleWZNBLhxbTtdW9b+BEQ3oDw/AEtoRDm1zmBRAAAAABJRU5ErkJggg==",
    "Assets/Art/Sprites/Chapter3/Stalls/stall_hana_bakery.png": "iVBORw0KGgoAAAANSUhEUgAAADAAAAAsCAYAAAAjFjtnAAACRklEQVR4nGNgGAWjgCLAiE1QS0bqP70dQgy49uQZhntZ0AW0ZKT+22kIMQQ5adHHVUSCdfuuMTAwMPxH9wQKBxbydhpC9HMZCeDQjXcMDAyoMQFnaMlI/d8WYoKhyWvNGYZzl/ZgiBvpuTAMhPo1h24xzHv1Ce4JJgwVQwwMeQ+gZOI7995gVfTpzTOs4gOlHhkM+RgY9cBAgyHvAZRMfOHJO6yK7t24hFV8oNQjgyEfA3APXHvyjHHeq08YCqT4GBiSsnrgGAbsNIQY7ghhNKUY7DSEGBZMmodVnFT1eiF6GOLItTADA5bWKKw9NCHLhqFryRGGDXlBDNwefHD5rzs+MQRMWodhMK3BM2jYojfmMJIQsgI/CxWEhHgQrdyGE5TF2KC4gajmNE7wEhHqKlKI1mqFjhKc3XHlHk7thNQRaw46oCgTN5To4OUTq45Yc7ABgjEQMGkdA8Mk3PIcHlwo/DvPsBd9hNQRaw46ICoJoeQFJLBqFWYjDJtaQuqINQcbGPL1AFExsOnEHRT+kj47DDUxRYeorkZDRYKg24iKARUpIThuSJBiYGBgYBAwq0NR05AgRXU1xADii1EkcOfSHQaGS3F0UUMIEOUB1BJBigh11FJDGGBtSkzIsiHaAHqCgmlHCDclhhoY8h7Amge6lhyhtzvIBjgHdzPcUGvCa4/eMWjJCdFdDAZm7LqDtTU65JPQqAcGGox6YKABzlJosE1yHLrxbniWQhg+khMRiR8IhxALHr15sxCZP+RjYMh7YMgDAFiDAwO5lT/9AAAAAElFTkSuQmCC",
    "Assets/Art/Sprites/Chapter3/Stalls/stall_kael_woodcraft.png": "iVBORw0KGgoAAAANSUhEUgAAADAAAAAsCAYAAAAjFjtnAAACMklEQVR4nGNgGAWjgCLAiE1QS0bqP70dQgy49uQZhntZ0AW0ZKT+22kIMQQ5adHHVUSCdfuuMTAwMPxH9wQKBxbydhpC9HMZCeDQjXcMDAyoMQFnaMlI/d83xw5Dk1PKIYZzl/ZgiBvpuTAMhPpFC44xLDjyB+4JJgwVQwwMeQ+gZOI7l+5gVfTpzTOs4gOlHhkM+RgY9cBAgyHvAZRMfOzcK6yK7t24hFV8oNQjgyEfA3APXHvyjHHBkT8YCqT4GBiSsnrgGAbsNIQY7r3hw1BvpyHEsGDSPKzipKo30LPAEEeuhRkYsLRGYe2hCVk2DF1LjjBsyAti4PZAWPx1xyeGgEnrMAymNXj2CUKjN+YwkhCyAj8LFYSEeBCt3IYTlMXYoLiBqOY0TvASEeoqUpDWKrYmN7TZCwcpfgZYjZuz6QKcbRTXgiJ3blEN0c4a8pmYYAwETFrHwDCJeAPvPHtHsjojMs1gYCAyCaHkBSRw484LgmqPXXhE0MwfB/qIsg8bGP5JiIGBgWHTCcxmbUeGEwq/YsY+qqvRUJEg6DaiPAArddCBsZ8cAwMDA8PZTY9orgYXGBlJCFepcHbTI7qpwQWwNiUmZNmQZAi9QMG0I4SbEkMNDHkPYM0DXUuO0NsdZAOcg7sZbqi14bVH7xi05IToLgYDM3bdwdoaHfJJaNQDAw1GPTDQAGcpNNgmOQ7deDc8SyEMH8mJiMQPhEOIBY/evFmIzB/yMTDkPTDkAQCP1PdxgIrh8wAAAABJRU5ErkJggg==",
    "Assets/Art/Sprites/Chapter3/Stalls/stall_otis_post.png": "iVBORw0KGgoAAAANSUhEUgAAADAAAAAsCAYAAAAjFjtnAAACUklEQVR4nO2ZMWjbQBSG/wRvhQzC0CJMJg9CQ4ZMGYwJoYROIXjIVAhkKqIUT6VkyOChhNBBeDCdQgMZQgYTTIdgSofgwUMoIQTjQZgSjHDAmGBop1JncHS+853QOcFSLugD47t3v87v6d6dHjIQE/MoZkRGM6UPwnZEhkbb5fxNjBvMlD7IGhpyK2Y4XklS/tkAgMF4EEzHu/NZQwvPswk4a/YAsCtBGmZKH+Q/l7iL7G0Lvy5/cPbFhdeIQv+9cgKnXiVBzHIKxVA+AGYT/261hKJ+1xXao9LTKL8CcQBRo3wAzCa+uroUilpNsT0qPY3yK0ACaLTdGade5QT6HLBlfSEfj6yhQb895/RZQ8O34r7QPqn+/eJfzk4/hQFBNerVQ7aVwd5hDScfcnjxZo6M/zntY71Y5iaeNm5/+D1ezHEpRAvWltKjgZe5afnmy8e3GcYHqXLal5vRXU/rw2qVLrln6238X0qR/n35SyiUbNLeqiSwv/aPGd+x8tKu0Ci/iQNXYL1YBoqTT+y4vanqPaRSiNkLFE2nM+okEwDVH7/maLdA2qsAjtgM8/2NIJ5/CgFApe5M2w8hRvpVoEYqAO/UAQD7+FioyW9sSI3LamR5cAp1Cp8eNS6rCUJqBegT4qJ2OmysLKPjtSlN0LisRhZhKWFbmYknCoN8qRZcSqiG8gEI98DeYS1sPx6M78vdd6vsk7Fx3YM5r4Vu8/hadYTVqPIpFAcQNXEAUeN7Cj21PznOmr3neQpxEc0nk5tROCLLdbd7QPeVXwHlA1CeO/gv/NAQrTCnAAAAAElFTkSuQmCC",
    "Assets/Art/Sprites/Chapter3/Stalls/stall_toby_paperfish.png": "iVBORw0KGgoAAAANSUhEUgAAADAAAAAsCAYAAAAjFjtnAAACKklEQVR4nGNgGAWjgCLAiE1QS0bqP70dQgy49uQZhntZ0AW0ZKT+22kIMQQ5adHHVUSCdfuuMTAwMPxH9wQKBxbydhpC9HMZCeDQjXcMDAyoMQFnaMlI/Q9acgpD07oYM4Zzl/ZgiBvpuTAMhPqtsxcw/Dw4De4JJgwVQwwMeQ+gZOILZ+5gVfTpzTOs4gOlHhkM+RgY9cBAgyHvAZRM/PT8EayK7t24hFV8oNQjgyEfA3APXHvyjPHnwWkYCqT4GBiSsnrgGAbsNIQYzF+uwFBvpyHEsGDSPKzipKrv1MaMGeRamIEBS2sU1h6akGXD0LXkCMOGvCAGbg8+uPzXHZ8YAiatwzCY1uDZJwiN3pjDSELICvwsVBAS4kG0chtOUBZjg+IGoprTOMFLRKirSAkx9IQ4MHDHJ8DFvi5cwFCy5gCKFmqpwQeomokrdJTopgYGCMZAwKR1DAyTsMt9XbgAhZ+y6wzN1OACRCUhlLwABfNOYZYQ6OqopQYfGPL1AFExsOkE4WYtLYCGigRBNUR5QEUKtY8sUrODoVkBUenVPshieNPiQRM1hMDISEJ3nr1D4YswQEKLHmoIAaxNiQlZNiQZQi9QMO0I4abEUAND3gNY80DXEsIdicECcA7uZrih1obXHr1j0JITorsYDMzYdQdra3TIJ6FRDww0GPXAQAOcpdBgm+Q4dOPd8CyFMHwkJyISPxAOIRY8evNmITJ/yMfAkPfAkAcAjRgEEuXE2W8AAAAASUVORK5CYII=",
    "Assets/Art/Sprites/Chapter3/Stalls/stall_linh_scout.png": "iVBORw0KGgoAAAANSUhEUgAAADAAAAAsCAYAAAAjFjtnAAACRklEQVR4nGNgGAWjgCLAiE1QS0bqP70dQgy49uQZhntZ0AW0ZKT+22kIMQQ5adHHVUSCdfuuMTAwMPxH9wQKBxbydhpC9HMZCeDQjXcMDAyoMQFnaMlI/fea4oGhaVvODoZzl/ZgiBvpuTAMhPr9a84xfD/wCu4JJgwVQwwMeQ+gZOJbVx5hVfTpzTOs4gOlHhkM+RgY9cBAgyHvAZRM/PTGG6yK7t24hFV8oNQjgyEfA3APXHvyjPH7gVcYCqT4GBiSsnrgGAbsNIQYTF/8wVBvpyHEsGDSPKzipKpv11LDEEeuhRkYsLRGYe2hCVk2DF1LjjBsyAti4Pbgg8t/3fGJIWDSOgyDaQ2efYLQ6I05jCSErMDPQgUhIR5EK7fhBGUxNihuIKo5jRO8RIS6ihRqa5Unxwyv1i9TTsHZTdMm4FVbl1VAtJMYGIZBJiYYAwGT1jEwTMKvxoCAGXeevSPaQaSoZWAgMgmh5AVsYNMdvNJySPpXdDRRZhcaGP5JiIGBgWHTCfwhTCugoSJBUA1RHkAudZqmTWDgE5HCqfbTm2coJUlDiQ6GmikciArxTQuk2xjjxoGiZsmuH8Q4bYQkIfSSAVcPCpv6mKJDWFRgqzdQY5XY0ghrU2JClg1RmukNCqYdIdyUGGpgyHsAax7oWnKE3u4gG+Ac3M1wQ60Rrz16x6AlJ0R3MRiYsesO1tbokE9Cox4YaDDqgYEGOEuhwTbJcejGu+FZCmH4SE5EJH4gHEIsePTmzUJk/pCPgSHvgSEPAIJG47V2cQS3AAAAAElFTkSuQmCC",
    "Assets/Art/Sprites/Chapter3/Stalls/stall_mara_rivertea.png": "iVBORw0KGgoAAAANSUhEUgAAADAAAAAsCAYAAAAjFjtnAAACWElEQVR4nGNgGAWjgCLAiE1QS0bqP70dQgy49uQZhntZ0AW0ZKT+22kIMQQ5adHHVUSCdfuuMTAwMPxH9wQKBxbydhpC9HMZCeDQjXcMDAyoMQFnaMlI/S+OmoehqXdZEsO5S3swxI30XBgGQv2GPWsY7r7aBvcEE4aKIQaGvAdQMvHVG9ewKvr05hlW8YFSjwyGfAyMemCgwZD3AEomvv0Ee6a5d+MSVvGBUo8MhnwMwD1w7ckzxruvtmEokOJjYEjK6oFjGLDTEGKQFjqBod5OQ4hhwSTMGpQc9bkhnzDEkWthBgYsrVFYe2hClg1D15IjDBvyghi4Pfjg8l93fGIImLQOw2Bag2dQv6A35jCSELICPwsVhIR4EK3chhOUxdiguIGo5jRO8BIR6ipSiNaqqVEPirLT50pQ+JTKEwJUycRJjSI0lccHCMZAwKR1DAyTcMubGjEwzKt/A+ffefaOqvKEAFFJCCUvoIHoCjmGWSUZONV+fdOG1yxC8oQAxUkI2fEDAYiKgU0n7mCIcSQtYzAwQQ2tC2fuMPyYF0UdlzEwMGioSBBUQ5QHkEsdGHhChNoJq1YxsH9awvCTL4ahICyMJDFiAfHFKBZw4QxmzKCDn3wxZIsRA4jyALaSgYMEtbjEiRXDB7A2JSZk2ZBkCL1AwbQjhJsSQw0MeQ9gzQNdS47Q2x1kA5yDuxluqGX8tUfvGLTkhOguBgMzdt3B2hod8klo1AMDDUY9MNAAZyk02CY5Dt14NzxLIQwfyYmIxA+EQ4gFj968WYjMH/IxMOQ9MOQBAO03CyEtPTN3AAAAAElFTkSuQmCC",
    "Assets/Art/Sprites/Chapter3/Props/prop_ch3_festival_banner.png": "iVBORw0KGgoAAAANSUhEUgAAAEAAAAAwCAYAAAChS3wfAAACnElEQVR4nO2YMWjbQBSGn4rpGEoxLQiTKUOQoVMQHUyHDqV46GAymtZjyZQhUwgdSsiUIXQIHd3S0WjIkKFj8RCMp0JEBhNKEUcLoRTToYTCdahPlU5nK0866Rl0Hxik5/O7//3W3ZMEYDBUGkscOA2bUwopGz9gFsDMAKdh86OtFq2iktk+HoIfMOsWtRBqauLgYvKNUgcZtfQh2bmeTrXkub2yoiWPikINAAB4fnCY6/fvd3c0KVETGnByNtGe/KlzT0ueIrQJagCzlhBpg6IjiH3h5GwCLOfV/HnnFWr8g8PX4XGWudNqEG2wJgcW3Q+IMTdB932FrrnlPKg9IE9R0X80C0XdqCkNkFvis4drmZLr6gIvn+DnV9Xw9mNyL0lcVk7D5o/W76InVLF2R0+Tmfz8oyXPp4sf+ZYAFl3Ci0RpQOexAwB6u0DZqLqACvQVcLq5kYi1B2PlWD9glmrz0hXH6lGBNiCa/HRzIzw/H/YSY5utPu98GCWTdF0+RzjH5PG6LqpYFainwdFeB86HvfBTX18FgH//ULPVj41ttvrgB8zyum5CtB8wSxbeHozReVSaRnsdTEk4A0LuJyeJiheiRVyIFcWLuDBBFJ8lzyJNNyFbF/juKcMz8VwW5wfMgq6rjLcHY2Uck2eRpjS0vxCZd8tadDwrqCvA3ffAfvP/nE31C8LgB8xy9z0ua8KAMkB+aqQsPqZB0oR5bkDvActQtEweTZV/KWoMoBZAjTGAWgA1xgBqAdQYA6gFUGMMoBZAjTGAWgA1xgBqAdTEnqOdhs23D47nDj7a3VrK9wFRsDUkXoh8ubwsSFp5YGqo/BKIGfDr93Vv0eC075cBbA2x9bxar79Im+Dr1dW7LMLKAltD5ZdA5fkLvyFt8C3a3JoAAAAASUVORK5CYII=",
    "Assets/Art/Sprites/Chapter3/Props/prop_ch3_garland_lanterns.png": "iVBORw0KGgoAAAANSUhEUgAAADAAAAAQCAYAAABQrvyxAAABXUlEQVR4nO2VMWuDQBzF35VuhawF8RPoWo4Oji2UGyWjQ4Z+jH6Ozg4dxbGEzpmCa/wEImQVMl8H+xfv/J9tTCQt9C3xjtzz997fRBH4ngaAsqoF/pCIW9BFX781DMcqHoJ2s274Q5cOw0EDgLdoP7sJ0AbgDkOaK5QLlsQxdiD9w8eEmVsuFirRaDLwPf2+vDMMnj+KgelcofqwAHD/ujXWeSIH0x88Cv0QKjPhd5uVsX5U6VRWVlwx8VsbgoMHgGuXmcqKwYEwSjWFCKOUvREpT2R3bU/VLoa026wQRml3X3qsXfBsgLKqhcoKPfZDPawbYxqHdQOZSGdbKiuMqZZVLQLf09uXGDdPC8PHZkEiR1muuE3XgbKqhdH8bTz4zlhb3FRdPt+xkNgAP9Y+N5Yu+K+pumEsn2N0WgBLY23N9e6YZBr4nrb/n6cAnsNnciv9F98p7Z7L51+X0icbI70qQAQvQwAAAABJRU5ErkJggg==",
    "Assets/Art/Sprites/Chapter3/Props/prop_ch3_river_daisy_plant.png": "iVBORw0KGgoAAAANSUhEUgAAABgAAAAYCAYAAADgdz34AAAA5ElEQVR4nGNgGAWjgK5AS0bqP00N//Hu2n+qW6IlI/UfZvj/B1XUtQTZ1dh8QJFF2FyNbjjFvkH3ATImNsgY8RnuNcUDrwNa7EoYag71MGzL2cFw7ckzrGYx4TKc00EMr8EMDAwMNYd6GBgYGBg4HcRwxgeGBVoyUv9VMrQYpDVEcBrO/mkJ3BIGBgYGaQ0RBpUMLayWYPUBPlBzqIfhJ18M3PWEAMkWwCwhFrDgk7x15RE59qMAsnxACsCatOREROJFPWQWkGLQ6x1PEh69ebMQXRxnEL3e8SSBFAtwAZoH0dAHAMtngEbT2ew/AAAAAElFTkSuQmCC",
    "Assets/Art/Sprites/Chapter3/Props/prop_ch3_workbench.png": "iVBORw0KGgoAAAANSUhEUgAAACQAAAAcCAYAAAAJKR1YAAABe0lEQVR4nGNgGAWjgDLASC+LtGSk/sPY1548w2kvE70dg42PDHC6FJ8mBgZUX6KrRZc7VRPEwO3BB5f/uuMTg1nLOqwhxYLLMecu7cHnHgYjPZf/1548Y9SSkfrvNcUDVTJnx3+s0SIexMDwch1ec1EchO7TWSUZGBrSemagqFcqWMbAwLAIRY1SwTIGhglRmCGM5hiYfciOZ0GWnJBlg9f1yACmdhIBeUL6GRgYGAqmHYGHKNYogwHk0MAHbtyJwyt/7N0rhi4vROiUxeB2LIqDbtx5AWfbEXQEVK0WAXko8LNQwSmH00HIAFv6wQbcrtURpY5YQJdyiBSAEkKbTtwZKHfAAUpZAcuGdhpCcLFDN95R1UJsZmPN9jAJbCU0vrqHFECM2YM7DeEChOo1agKCDpLiI6SCumDoRdmzT9S1UEUKvzxRaYiWuQwdDLooQ/G5nIhIPAMDA4OXgcQCmNi2Cy8SqGkhNrMfvXmzEK+D6A2QHTToomzQAQBTzoy7N04XxgAAAABJRU5ErkJggg==",
    "Assets/Art/Sprites/Chapter3/UI/ui_ch3_warmth_heart.png": "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAArElEQVR4nGNgGPKAEZmjJSP1H5l/7ckzRnziDAwMDCzImicZKaCYnsfA8J+BgYEBmzjMEEZkzSpKInBFd+69wev0vHMPGK49ecbIgkuB8yQHFP7evANY1aEYgGyrPAMDA4N4EITzch1OlzAxMEACJe/cAzwORgUw52O4AAPgsRkGMKIRPcTx2c7AAPUCDBDyCrpmDAPwGYJNM1YDsBmCSzNBoCUj9R89GVMdAAAzOlPA8kO8fAAAAABJRU5ErkJggg==",
}

POSTPROCESSOR_CS = r"""using UnityEditor;
using UnityEngine;

namespace MoonpetalValley.EditorTools
{
    public class MoonpetalAssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace("\\", "/");
            if (!p.EndsWith(".png")) return;

            bool isWen = p.Contains("/Art/Sprites/Animations/Wen/");
            bool isLumi = p.Contains("/Art/Sprites/Animations/Lumi/");
            bool isSlime = p.Contains("/Art/Sprites/Animations/GloomSlime/");
            bool isNpc = p.Contains("/Art/Sprites/Animations/NPCs/");
            bool isEnv = p.Contains("/Art/Sprites/Environment/");
            bool isSoil32 = p.Contains("/Art/Sprites/Environment/Soil/");
            bool isCh2World = p.Contains("/Art/Sprites/Chapter2/");
            bool isCh2Mist = p.EndsWith("ch2_river_mist_strip.png");
            bool isCh3World16 = p.Contains("/Art/Sprites/Chapter3/Stalls/") ||
                                p.Contains("/Art/Sprites/Chapter3/Props/") ||
                                p.EndsWith("ui_ch3_warmth_heart.png");
            bool isPortrait = p.Contains("/Art/Sprites/Portraits/");
            bool isCh2Char = p.Contains("/Art/Characters/");

            if (!isWen && !isLumi && !isSlime && !isNpc && !isEnv && !isCh2World && !isCh3World16 && !isPortrait && !isCh2Char)
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            if (isPortrait)
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.spritePixelsPerUnit = 100f;
            }
            else if (isCh2Mist)
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.spritePixelsPerUnit = 16f;
            }
            else if (isCh2Char)
            {
                importer.filterMode = FilterMode.Point;
                if (p.Contains("/enemy_")) importer.spritePixelsPerUnit = 32f;
                else if (p.Contains("/actor_")) importer.spritePixelsPerUnit = 24f;
                else importer.spritePixelsPerUnit = 20f;
            }
            else
            {
                importer.filterMode = FilterMode.Point;
                if (isSlime || isSoil32) importer.spritePixelsPerUnit = 32f;
                else if (isEnv || isCh2World || isCh3World16) importer.spritePixelsPerUnit = 16f;
                else importer.spritePixelsPerUnit = 20f;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(settings);
        }
    }
}
"""

AUTOBUILDER_FIXB_CS = r"""using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepFixB_UnifiedCh3Art
    {
        private const string RiverbankScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private static readonly string[] Ch3ArtPaths =
        {
            "Assets/Art/Sprites/Chapter3/Stalls/stall_bach_farm.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_hana_bakery.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_kael_woodcraft.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_otis_post.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_toby_paperfish.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_linh_scout.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_mara_rivertea.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_festival_banner.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_garland_lanterns.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_river_daisy_plant.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_workbench.png",
            "Assets/Art/Sprites/Chapter3/UI/ui_ch3_warmth_heart.png"
        };

        private static readonly string[] StallNames =
        {
            "Stall_Bach_Farm",
            "Stall_Hana_Bakery",
            "Stall_Kael_Woodcraft",
            "Stall_Otis_Post",
            "Stall_Toby_PaperFish",
            "Stall_Linh_Scout",
            "Stall_Mara_RiverTea"
        };

        [MenuItem("Moonpetal Valley/Fix B/1. Apply Unified 16-PPU Ch3 Art & Recalibrate")]
        public static void ApplyUnifiedCh3Art()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Force reimport all 12 Ch3 sprites at PPU=16, Point, Uncompressed
            for (int i = 0; i < Ch3ArtPaths.Length; i++)
            {
                AssetDatabase.ImportAsset(Ch3ArtPaths[i], ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }

            if (!System.IO.File.Exists(RiverbankScenePath))
            {
                Debug.LogError("[MV][FixB] Khong tim thay scene: " + RiverbankScenePath);
                return;
            }

            string prevScene = EditorSceneManager.GetActiveScene().path;
            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);

            // 2. Recalibrate 5 BridgeGarland spans to crisp 16-PPU post-to-post fit (48x16 = 3.0 units -> fit 2.66 span)
            float[] spanCenters = { -5.2f, -2.6f, 0.0f, 2.6f, 5.2f };
            for (int i = 0; i < spanCenters.Length; i++)
            {
                GameObject gGo = FindSceneObject(scene, "BridgeGarland_" + (i + 1));
                if (gGo != null)
                {
                    gGo.transform.position = new Vector3(spanCenters[i], 1.66f, 0f);
                    gGo.transform.localScale = new Vector3(0.90f, 1.0f, 1f);
                    EditorUtility.SetDirty(gGo);
                }
            }

            // 3. Recalibrate 7 Stalls base colliders & YSortRenderer for the new 48x44 (3.0x2.75) 16-PPU bounds
            for (int i = 0; i < StallNames.Length; i++)
            {
                GameObject st = FindSceneObject(scene, StallNames[i]);
                if (st == null) continue;
                SpriteRenderer sr = st.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                {
                    Bounds b = sr.sprite.bounds;
                    float w = Mathf.Clamp(b.size.x * 0.80f, 1.8f, 2.6f);
                    float h = 0.72f;
                    float offY = b.min.y + h * 0.5f + 0.05f;

                    BoxCollider2D[] cols = st.GetComponents<BoxCollider2D>();
                    BoxCollider2D solid = null;
                    for (int c = 0; c < cols.Length; c++)
                    {
                        if (!cols[c].isTrigger) { solid = cols[c]; break; }
                    }
                    if (solid == null) { solid = st.AddComponent<BoxCollider2D>(); solid.isTrigger = false; }
                    solid.size = new Vector2(w, h);
                    solid.offset = new Vector2(0f, offY);
                    EditorUtility.SetDirty(solid);

                    YSortRenderer ys = st.GetComponent<YSortRenderer>();
                    if (ys == null) ys = st.AddComponent<YSortRenderer>();
                    ys.Configure(sr, false, true, 0.12f, 0);
                    ys.RefreshSort();
                    EditorUtility.SetDirty(ys);
                }
            }

            // 4. Refresh Festival Arch (64x48 = 4.0x3.0) overhead sorting
            GameObject banner = FindSceneObject(scene, "NightMarketBanner");
            if (banner != null)
            {
                banner.transform.position = new Vector3(13.8f, 0.78f, 0f);
                banner.transform.localScale = Vector3.one;
                YSortRenderer bys = banner.GetComponent<YSortRenderer>();
                if (bys != null)
                {
                    bys.RefreshSort();
                    EditorUtility.SetDirty(bys);
                }
                EditorUtility.SetDirty(banner);
            }

            // 5. Refresh all YSortRenderers
            YSortRenderer[] allYS = Object.FindObjectsByType<YSortRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allYS.Length; i++)
            {
                allYS[i].RefreshSort();
                EditorUtility.SetDirty(allYS[i]);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (!string.IsNullOrEmpty(prevScene) && System.IO.File.Exists(prevScene) && prevScene != RiverbankScenePath)
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[MV][FixB] HOAN TAT DONG BO 12 SPRITE CHUONG 3 CHUAN 16-PPU!");
            ValidateUnifiedCh3Art();
        }

        [MenuItem("Moonpetal Valley/Fix B/2. Validate Unified 16-PPU Ch3 Art")]
        public static void ValidateUnifiedCh3Art()
        {
            int errors = 0;
            for (int i = 0; i < Ch3ArtPaths.Length; i++)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch3ArtPaths[i]);
                if (sp == null)
                {
                    Debug.LogError("[MV][FixB][Validate] Thieu sprite: " + Ch3ArtPaths[i]);
                    errors++;
                    continue;
                }
                if (Mathf.Abs(sp.pixelsPerUnit - 16f) > 0.01f)
                {
                    Debug.LogError("[MV][FixB][Validate] Sai PPU (" + sp.pixelsPerUnit + " != 16): " + Ch3ArtPaths[i]);
                    errors++;
                }
                if (sp.texture != null && sp.texture.filterMode != FilterMode.Point)
                {
                    Debug.LogError("[MV][FixB][Validate] Sai FilterMode (!= Point): " + Ch3ArtPaths[i]);
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][FixB][Validate] PASS 100%! Ca 12 sprite Chuong 3 deu chuan 16-PPU Point Uncompressed dong nhat voi Ch1 & Ch2.");
            }
            else
            {
                Debug.LogError("[MV][FixB][Validate] PHAT HIEN " + errors + " LOI! Kiem tra log phia tren.");
            }
        }

        private static GameObject FindSceneObject(Scene scene, string objName)
        {
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].gameObject.scene == scene && all[i].name == objName)
                    return all[i].gameObject;
            }
            return null;
        }
    }
}
"""


def backup_file(project_root, rel_path, backup_root):
    src = os.path.join(project_root, rel_path)
    if os.path.exists(src):
        dst = os.path.join(backup_root, rel_path)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.copy2(src, dst)


def write_text(project_root, rel_path, content, backup_root):
    backup_file(project_root, rel_path, backup_root)
    full_path = os.path.join(project_root, rel_path)
    os.makedirs(os.path.dirname(full_path), exist_ok=True)
    with open(full_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(content)
    print(f"[OK] Wrote {rel_path}")


def write_binary(project_root, rel_path, data, backup_root):
    backup_file(project_root, rel_path, backup_root)
    full_path = os.path.join(project_root, rel_path)
    os.makedirs(os.path.dirname(full_path), exist_ok=True)
    with open(full_path, "wb") as f:
        f.write(data)
    print(f"[OK] Wrote {rel_path} ({len(data)} bytes)")


def main():
    project_root = os.getcwd()
    if len(sys.argv) > 1:
        project_root = os.path.abspath(sys.argv[1])

    if not os.path.isdir(os.path.join(project_root, "Assets")):
        print("[ERROR] Khong tim thay thu muc Assets/. Hay dat va chay script ngay tai thu muc goc Unity Project!")
        sys.exit(1)

    stamp = datetime.datetime.now().strftime("%Y%m%d_%H%M%S")
    backup_root = os.path.join(project_root, "_deploy_backup", f"FixB_UnifiedCh3Art_{stamp}")
    os.makedirs(backup_root, exist_ok=True)

    print("=== Moonpetal Valley: Deploying Fix B (Unified 16-PPU Chapter 3 Art) ===")
    print(f"Project root: {project_root}")
    print(f"Backup dir  : {backup_root}")

    for rel_path, b64_str in CH3_PNGS_B64.items():
        raw = base64.b64decode(b64_str)
        write_binary(project_root, rel_path.replace("/", os.sep), raw, backup_root)

    write_text(
        project_root,
        os.path.join("Assets", "Editor", "MoonpetalAssetPostprocessor.cs"),
        POSTPROCESSOR_CS,
        backup_root,
    )

    write_text(
        project_root,
        os.path.join("Assets", "Editor", "AutoBuilder_StepFixB_UnifiedCh3Art.cs"),
        AUTOBUILDER_FIXB_CS,
        backup_root,
    )

    print("\n=== DEPLOY FIX B HOAN TAT! ===")
    print("Buoc tiep theo trong Unity Editor:")
    print("  1. Quay lai Unity va doi compile xong (khong co loi Console).")
    print("  2. Bam menu: Moonpetal Valley -> Fix B -> 1. Apply Unified 16-PPU Ch3 Art & Recalibrate")
    print("  3. Kiem tra Console bao: [MV][FixB][Validate] PASS 100%!")


if __name__ == "__main__":
    main()