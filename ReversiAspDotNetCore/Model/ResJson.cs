////////////////////////////////////////////////////////////////////////////////
///	@file			ResJson.cs
///	@brief			レスポンスJSONクラス実装ファイル
///	@author			Yuta Yoshinaga
///	@date			2020.07.27
///	$Version:		$
///	$Revision:		$
///
/// Copyright (c) 2020 Yuta Yoshinaga.
///
/// Released under the MIT License. See the LICENSE file for details.
////////////////////////////////////////////////////////////////////////////////

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ReversiAspDotNetCore
{
	////////////////////////////////////////////////////////////////////////////////
	///	@class		ResJson
	///	@brief		レスポンスJSONクラス実装ファイル
	///
	////////////////////////////////////////////////////////////////////////////////
	public class ResJson
	{
		#region メンバ変数
        private string _auth;										//!< リターン値
        private CallbacksJson _callbacks;							//!< コールバックス
		#endregion

		#region プロパティ
		///	@brief	処理結果を示す文字列
		public string auth
		{
			get { return _auth; }
			set { _auth = value; }
		}
		///	@brief	クライアントで実行するコールバック一覧
		public CallbacksJson callbacks
		{
			get { return _callbacks; }
			set { _callbacks = value; }
		}
		#endregion

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コンストラクタ
		///	@fn				ResJson()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ResJson()
		{
            this.callbacks = new CallbacksJson();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コピー
		///	@fn				ResJson Clone()
		///	@return			オブジェクトコピー
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ResJson Clone()
		{
			return (ResJson)MemberwiseClone();
		}
	}
}
