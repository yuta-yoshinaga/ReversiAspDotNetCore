////////////////////////////////////////////////////////////////////////////////
///	@file			CallbacksJson.cs
///	@brief			コールバックJSONクラス実装ファイル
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
	///	@class		CallbacksJson
	///	@brief		コールバックJSONクラス実装ファイル
	///
	////////////////////////////////////////////////////////////////////////////////
	public class CallbacksJson
	{
		#region メンバ変数
		private List<FuncsJson> _funcs;             //!< ファンクションズ
		#endregion

		#region プロパティ
		///	@brief	クライアントに返すコールバック関数の一覧
		public List<FuncsJson> funcs
		{
			get { return _funcs; }
			set { _funcs = value; }
		}
		#endregion

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コンストラクタ
		///	@fn				CallbacksJson()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public CallbacksJson()
		{
            this.funcs = new List<FuncsJson>();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コピー
		///	@fn				CallbacksJson Clone()
		///	@return			オブジェクトコピー
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public CallbacksJson Clone()
		{
			return (CallbacksJson)MemberwiseClone();
		}
	}
}
